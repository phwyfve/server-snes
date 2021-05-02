
#ifndef EXAMPLES_UNITYPLUGIN_CUSTOM_AUDIO_CAPTURE_H_
#define EXAMPLES_UNITYPLUGIN_CUSTOM_AUDIO_CAPTURE_H_

// additional includes
#include "modules/audio_device/audio_device_impl.h"
#include "pc/local_audio_source.h"

class CustomLocalAudioSource : public webrtc::LocalAudioSource
{
public:

    static rtc::scoped_refptr<CustomLocalAudioSource> Create(const std::string& sTrackName, const cricket::AudioOptions& audio_options)
    {
        rtc::scoped_refptr<CustomLocalAudioSource> source(
            new rtc::RefCountedObject<CustomLocalAudioSource>(sTrackName, audio_options));
        return source;
    }

    const cricket::AudioOptions options() const override { return m_Options; }

    void AddSink(webrtc::AudioTrackSinkInterface* sink) override
    {
        m_pAudioTrackSinkInterface = sink;
    }
    void RemoveSink(webrtc::AudioTrackSinkInterface* sink) override
    {
        m_pAudioTrackSinkInterface = 0;
    }

    void OnData(const void* pAudioData, int nBitPerSample, int nSampleRate, size_t nNumChannels, size_t nNumFrames)
    {
        if (m_pAudioTrackSinkInterface)
        {
            m_pAudioTrackSinkInterface->OnData(pAudioData, nBitPerSample, nSampleRate, nNumChannels, nNumFrames, 
                                               webrtc::Clock::GetRealTimeClock ()->CurrentNtpInMilliseconds ());
        }
    }

protected:

    CustomLocalAudioSource(const std::string& sTrackName, const cricket::AudioOptions& audio_options) : m_sTrackName(sTrackName), m_Options(audio_options), m_pAudioTrackSinkInterface(0)
    {
    }

    ~CustomLocalAudioSource() override {}

private:
    std::string m_sTrackName;
    cricket::AudioOptions m_Options;
    webrtc::AudioTrackSinkInterface* m_pAudioTrackSinkInterface;
};



#endif  // EXAMPLES_UNITYPLUGIN_CUSTOM_AUDIO_CAPTURE_H_
