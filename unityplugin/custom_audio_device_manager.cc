#include "custom_audio_device_manager.h"

#include <algorithm>
#include <cstdint>
#include <cstdlib>
#include <memory>
#include <string>
#include <type_traits>
#include <utility>
#include <vector>

#include "api/array_view.h"
#include "common_audio/wav_file.h"
#include "modules/audio_device/include/audio_device_default.h"
#include "rtc_base/buffer.h"
#include "rtc_base/checks.h"
#include "rtc_base/event.h"
#include "rtc_base/logging.h"
#include "rtc_base/numerics/safe_conversions.h"
#include "rtc_base/platform_thread.h"
#include "rtc_base/random.h"
#include "rtc_base/ref_counted_object.h"
#include "rtc_base/synchronization/mutex.h"
#include "rtc_base/task_queue.h"
#include "rtc_base/task_utils/repeating_task.h"
#include "rtc_base/thread_annotations.h"
#include "rtc_base/time_utils.h"

namespace emu {

namespace {

using namespace webrtc;

constexpr int kFrameLengthUs = 10000;
constexpr int kFramesPerSecond = rtc::kNumMicrosecsPerSec / kFrameLengthUs;

// Pushed audio (PushAudioSample) is always delivered to WebRTC as 48 kHz
// stereo, whatever the rate of the source: emulator cores use rates such as
// 32040 Hz that are not a whole number of samples per 10 ms frame.
constexpr int kPushOutputRateHz = 48000;
constexpr int kPushOutputChannels = 2;
constexpr size_t kPushOutputFrames = kPushOutputRateHz / kFramesPerSecond;
// Amount of audio kept buffered to absorb the jitter of the producer, which
// delivers one burst per emulated video frame.
constexpr double kPushTargetBufferSec = 0.06;
// Above this the oldest audio is dropped so that latency stays bounded.
constexpr double kPushMaxBufferSec = 0.25;
// Largest correction of the resampling ratio used to follow the producer's
// clock (0.5% is not audible as a pitch change).
constexpr double kPushMaxRateAdjust = 0.005;

// CustomAudioDeviceModuleImpl implements an AudioDevice module that can act both as a
// capturer and a renderer. It will use 10ms audio frames.
class CustomAudioDeviceModuleImpl
    : public webrtc_impl::AudioDeviceModuleDefault<CustomAudioDeviceModule> {
 public:
  // Creates a new CustomAudioDeviceModule. When capturing or playing, 10 ms audio
  // frames will be processed every 10ms / |speed|.
  // |capturer| is an object that produces audio data. Can be nullptr if this
  // device is never used for recording.
  // |renderer| is an object that receives audio data that would have been
  // played out. Can be nullptr if this device is never used for playing.
  // Use one of the Create... functions to get these instances.
  CustomAudioDeviceModuleImpl(TaskQueueFactory* task_queue_factory,
                            std::unique_ptr<Capturer> capturer,
                            std::unique_ptr<Renderer> renderer,
                            float speed = 1)
      : task_queue_factory_(task_queue_factory),
        capturer_(std::move(capturer)),
        renderer_(std::move(renderer)),
        process_interval_us_(kFrameLengthUs / speed),
        audio_callback_(nullptr),
        rendering_(false),
        capturing_(false) {
    auto good_sample_rate = [](int sr) {
      return sr == 8000 || sr == 16000 || sr == 32000 || sr == 44100 ||
             sr == 48000;
    };

    if (renderer_) {
      const int sample_rate = renderer_->SamplingFrequency();
      playout_buffer_.resize(
          SamplesPerFrame(sample_rate) * renderer_->NumChannels(), 0);
      RTC_CHECK(good_sample_rate(sample_rate));
    }
    if (capturer_) {
      RTC_CHECK(good_sample_rate(capturer_->SamplingFrequency()));
    }
  }

  ~CustomAudioDeviceModuleImpl() override {
    StopPlayout();
    StopRecording();
  }

  int32_t Init() override {
    task_queue_ =
        std::make_unique<rtc::TaskQueue>(task_queue_factory_->CreateTaskQueue(
            "CustomAudioDeviceModuleImpl", TaskQueueFactory::Priority::NORMAL));

    RepeatingTaskHandle::Start(task_queue_->Get(), [this]() {
      ProcessAudio();
      return TimeDelta::Micros(process_interval_us_);
    });
    return 0;
  }

  int32_t RegisterAudioCallback(AudioTransport* callback) override {
    MutexLock lock(&lock_);
    RTC_DCHECK(callback || audio_callback_);
    audio_callback_ = callback;
    return 0;
  }

  int32_t StartPlayout() override {
    MutexLock lock(&lock_);
    RTC_CHECK(renderer_);
    rendering_ = true;
    return 0;
  }

  int32_t StopPlayout() override {
    MutexLock lock(&lock_);
    rendering_ = false;
    return 0;
  }

  int32_t StartRecording() override {
    {
      MutexLock fifo_lock(&fifo_lock_);
      ResetFifo();
    }
    MutexLock lock(&lock_);
    capturing_ = true;
    return 0;
  }

  int32_t StopRecording() override {
    MutexLock lock(&lock_);
    capturing_ = false;
    return 0;
  }

  bool Playing() const override {
    MutexLock lock(&lock_);
    return rendering_;
  }

  bool Recording() const override {
    MutexLock lock(&lock_);
    return capturing_;
  }

  // Appends |nbFrames| frames of interleaved 16 bit PCM to the capture FIFO.
  // Can be called from any thread, with any number of frames and at any
  // sample rate: ProcessAudio() resamples and cuts the stream into the 10 ms
  // frames WebRTC expects.
  void PushAudioSample (short* sample, int nbFrames, int SamplingFreqHz, int nChannels) override {
    if (sample == nullptr || nbFrames <= 0 || SamplingFreqHz <= 0 || nChannels <= 0)
      return;
    MutexLock lock(&fifo_lock_);
    if (SamplingFreqHz != fifo_rate_hz_) {
      fifo_rate_hz_ = SamplingFreqHz;
      ResetFifo();
    }
    // The FIFO always holds stereo frames.
    fifo_.reserve(fifo_.size() + static_cast<size_t>(nbFrames) * 2);
    for (int i = 0; i < nbFrames; ++i) {
      const short* frame = sample + static_cast<size_t>(i) * nChannels;
      fifo_.push_back(frame[0]);
      fifo_.push_back(nChannels > 1 ? frame[1] : frame[0]);
    }
    // Nobody is consuming, or the consumer is late: keep the newest audio.
    const size_t max_frames =
        static_cast<size_t>(fifo_rate_hz_ * kPushMaxBufferSec);
    if (fifo_.size() / 2 > max_frames) {
      const size_t target_frames =
          static_cast<size_t>(fifo_rate_hz_ * kPushTargetBufferSec);
      const size_t drop_frames = fifo_.size() / 2 - target_frames;
      fifo_.erase(fifo_.begin(), fifo_.begin() + drop_frames * 2);
      fifo_pos_ = 0.0;
    }
    fifo_used_ = true;
  }

  // Blocks until the Renderer refuses to receive data.
  // Returns false if |timeout_ms| passes before that happens.
  bool WaitForPlayoutEnd(int timeout_ms = rtc::Event::kForever) override {
    return done_rendering_.Wait(timeout_ms);
  }

  // Blocks until the Recorder stops producing data.
  // Returns false if |timeout_ms| passes before that happens.
  bool WaitForRecordingEnd(int timeout_ms = rtc::Event::kForever) override {
    return done_capturing_.Wait(timeout_ms);
  }

 private:
  void ProcessAudio() {
    MutexLock lock(&lock_);
    if (capturing_ && audio_callback_ && FillCaptureFrame()) {
      // 10ms of 48 kHz stereo audio, 2 bytes per sample.
      uint32_t new_mic_level = 0;
      audio_callback_->RecordedDataIsAvailable(
          capture_frame_, kPushOutputFrames, 2 * kPushOutputChannels,
          kPushOutputChannels, kPushOutputRateHz, 0, 0, 0, false,
          new_mic_level);
    }
    if (rendering_) {
      size_t samples_out = 0;
      int64_t elapsed_time_ms = -1;
      int64_t ntp_time_ms = -1;
      const int sampling_frequency = renderer_->SamplingFrequency();
      audio_callback_->NeedMorePlayData(
          SamplesPerFrame(sampling_frequency), 2 * renderer_->NumChannels(),
          renderer_->NumChannels(), sampling_frequency, playout_buffer_.data(),
          samples_out, &elapsed_time_ms, &ntp_time_ms);
      const bool keep_rendering = renderer_->Render(
          rtc::ArrayView<const int16_t>(playout_buffer_.data(), samples_out));
      if (!keep_rendering) {
        rendering_ = false;
        done_rendering_.Set();
      }
    }
  }
  void ResetFifo() RTC_EXCLUSIVE_LOCKS_REQUIRED(fifo_lock_) {
    fifo_.clear();
    fifo_pos_ = 0.0;
    fifo_primed_ = false;
  }

  // Produces the next 10 ms of 48 kHz stereo audio in |capture_frame_| from
  // the FIFO. Returns false as long as nothing was ever pushed.
  // The FIFO is resampled by linear interpolation. The ratio follows the fill
  // level of the FIFO, so the stream never drifts away from the producer:
  // without this the FIFO slowly empties or overflows, which is heard as
  // periodic crackling.
  bool FillCaptureFrame() {
    MutexLock lock(&fifo_lock_);
    if (!fifo_used_)
      return false;
    std::fill(std::begin(capture_frame_), std::end(capture_frame_), 0);

    const double available = static_cast<double>(fifo_.size() / 2) - fifo_pos_;
    const double target = fifo_rate_hz_ * kPushTargetBufferSec;
    if (!fifo_primed_) {
      // (Re)buffering after a start or an underrun: send silence.
      if (available < target)
        return true;
      fifo_primed_ = true;
    }

    double error = (available - target) / target;
    error = std::max(-1.0, std::min(1.0, error));
    const double step = (static_cast<double>(fifo_rate_hz_) / kPushOutputRateHz) *
                        (1.0 + kPushMaxRateAdjust * error);
    // Interpolation reads one frame after the current position.
    if (available < step * kPushOutputFrames + 2.0) {
      fifo_primed_ = false;
      return true;
    }

    double pos = fifo_pos_;
    for (size_t i = 0; i < kPushOutputFrames; ++i) {
      const size_t index = static_cast<size_t>(pos);
      const double frac = pos - static_cast<double>(index);
      const int16_t* a = &fifo_[index * 2];
      const int16_t* b = a + 2;
      for (int c = 0; c < kPushOutputChannels; ++c) {
        capture_frame_[i * kPushOutputChannels + c] =
            static_cast<int16_t>(a[c] + (b[c] - a[c]) * frac);
      }
      pos += step;
    }
    const size_t consumed = static_cast<size_t>(pos);
    fifo_.erase(fifo_.begin(), fifo_.begin() + consumed * 2);
    fifo_pos_ = pos - static_cast<double>(consumed);
    return true;
  }

  TaskQueueFactory* const task_queue_factory_;
  const std::unique_ptr<Capturer> capturer_ RTC_GUARDED_BY(lock_);
  const std::unique_ptr<Renderer> renderer_ RTC_GUARDED_BY(lock_);
  const int64_t process_interval_us_;

  mutable Mutex lock_;
  AudioTransport* audio_callback_ RTC_GUARDED_BY(lock_);
  bool rendering_ RTC_GUARDED_BY(lock_);
  bool capturing_ RTC_GUARDED_BY(lock_);
  rtc::Event done_rendering_;
  rtc::Event done_capturing_;

  std::vector<int16_t> playout_buffer_ RTC_GUARDED_BY(lock_);
  std::unique_ptr<rtc::TaskQueue> task_queue_;

  // Custom audio capture. The FIFO has its own lock so that the producer
  // never waits for the WebRTC audio pipeline.
  Mutex fifo_lock_;
  std::vector<int16_t> fifo_ RTC_GUARDED_BY(fifo_lock_);
  // Fractional read position in the first frame of the FIFO.
  double fifo_pos_ RTC_GUARDED_BY(fifo_lock_) = 0.0;
  int fifo_rate_hz_ RTC_GUARDED_BY(fifo_lock_) = 32000;
  bool fifo_primed_ RTC_GUARDED_BY(fifo_lock_) = false;
  bool fifo_used_ RTC_GUARDED_BY(fifo_lock_) = false;
  int16_t capture_frame_[kPushOutputFrames * kPushOutputChannels] = {};
};


class WavFileReader final : public CustomAudioDeviceModuleImpl::Capturer {
 public:
  WavFileReader(std::string filename,
                int sampling_frequency_in_hz,
                int num_channels,
                bool repeat)
      : WavFileReader(std::make_unique<WavReader>(filename),
                      sampling_frequency_in_hz,
                      num_channels,
                      repeat) {}

  int SamplingFrequency() const override { return sampling_frequency_in_hz_; }

  int NumChannels() const override { return num_channels_; }

  bool Capture(rtc::BufferT<int16_t>* buffer) override {
    buffer->SetData(
        CustomAudioDeviceModuleImpl::SamplesPerFrame(sampling_frequency_in_hz_) *
            num_channels_,
        [&](rtc::ArrayView<int16_t> data) {
          size_t read = wav_reader_->ReadSamples(data.size(), data.data());
          if (read < data.size() && repeat_) {
            do {
              wav_reader_->Reset();
              size_t delta = wav_reader_->ReadSamples(
                  data.size() - read, data.subview(read).data());
              RTC_CHECK_GT(delta, 0) << "No new data read from file";
              read += delta;
            } while (read < data.size());
          }
          return read;
        });
    return buffer->size() > 0;
  }

 private:
  WavFileReader(std::unique_ptr<WavReader> wav_reader,
                int sampling_frequency_in_hz,
                int num_channels,
                bool repeat)
      : sampling_frequency_in_hz_(sampling_frequency_in_hz),
        num_channels_(num_channels),
        wav_reader_(std::move(wav_reader)),
        repeat_(repeat) {
    RTC_CHECK_EQ(wav_reader_->sample_rate(), sampling_frequency_in_hz);
    RTC_CHECK_EQ(wav_reader_->num_channels(), num_channels);
  }

  const int sampling_frequency_in_hz_;
  const int num_channels_;
  std::unique_ptr<WavReader> wav_reader_;
  const bool repeat_;
};

class DiscardRenderer final : public CustomAudioDeviceModuleImpl::Renderer {
 public:
  explicit DiscardRenderer(int sampling_frequency_in_hz, int num_channels)
      : sampling_frequency_in_hz_(sampling_frequency_in_hz),
        num_channels_(num_channels) {}

  int SamplingFrequency() const override { return sampling_frequency_in_hz_; }

  int NumChannels() const override { return num_channels_; }

  bool Render(rtc::ArrayView<const int16_t> data) override { return true; }

 private:
  int sampling_frequency_in_hz_;
  const int num_channels_;
};

}  // namespace

size_t CustomAudioDeviceModule::SamplesPerFrame(int sampling_frequency_in_hz) {
  return rtc::CheckedDivExact(sampling_frequency_in_hz, kFramesPerSecond);
}

rtc::scoped_refptr<CustomAudioDeviceModule> CustomAudioDeviceModule::Create(
    TaskQueueFactory* task_queue_factory,
    std::unique_ptr<CustomAudioDeviceModule::Capturer> capturer,
    std::unique_ptr<CustomAudioDeviceModule::Renderer> renderer,
    float speed) {
  return new rtc::RefCountedObject<CustomAudioDeviceModuleImpl>(
      task_queue_factory, std::move(capturer), std::move(renderer), speed);
}

std::unique_ptr<CustomAudioDeviceModule::Renderer>
CustomAudioDeviceModule::CreateDiscardRenderer(int sampling_frequency_in_hz,
                                             int num_channels) {
  return std::make_unique<DiscardRenderer>(sampling_frequency_in_hz,
                                           num_channels);
}

std::unique_ptr<CustomAudioDeviceModule::Capturer>
CustomAudioDeviceModule::CreateWavFileReader(std::string filename, bool repeat) {
  WavReader reader(filename);
  int sampling_frequency_in_hz = reader.sample_rate();
  int num_channels = rtc::checked_cast<int>(reader.num_channels());
  return std::make_unique<WavFileReader>(filename, sampling_frequency_in_hz,
                                         num_channels, repeat);
}

}  // namespace emu
