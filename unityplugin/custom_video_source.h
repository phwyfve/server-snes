/*
 *  Copyright (c) 2017 The WebRTC project authors. All Rights Reserved.
 *
 *  Use of this source code is governed by a BSD-style license
 *  that can be found in the LICENSE file in the root of the source
 *  tree. An additional intellectual property rights grant can be found
 *  in the file PATENTS.  All contributing project authors may
 *  be found in the AUTHORS file in the root of the source tree.
 */

#ifndef EXAMPLES_UNITYPLUGIN_CUSTOM_VIDEO_CAPTURE_H_
#define EXAMPLES_UNITYPLUGIN_CUSTOM_VIDEO_CAPTURE_H_

// additional includes
#include "api/video/i420_buffer.h"
#include "media/base/adapted_video_track_source.h"
#include "modules/video_capture/video_capture.h"
#include "rtc_base/atomic_ops.h"

/// Wrapper for webrtc I420 buffer
class I420VideoFrame
{
public:
	virtual ~I420VideoFrame ()
	{}

	I420VideoFrame (int width, int height)
	{
		_i420Buffer = webrtc::I420Buffer::Create (width, height, width, (width + 1) / 2, (width + 1) / 2);
		webrtc::I420Buffer::SetBlack (_i420Buffer);
	}

	int w ()
	{
		return _i420Buffer->width ();
	}

	int h ()
	{
		return _i420Buffer->height ();
	}

	// Update image buffer and Set timestamp of the frame to now.
	void updateCustomFrame ()
	{
		_frame.reset (new webrtc::VideoFrame (_i420Buffer, rtc::Time32 (),
					  webrtc::Clock::GetRealTimeClock ()->CurrentNtpInMilliseconds (),
					  webrtc::kVideoRotation_0));
	}

	webrtc::VideoFrame* GetImpl ()
	{
		return _frame.get ();
	}

	// argbBuffer is a argb image buffer as created by unity GetRawTextureData
	int updateBlackFrame ()
	{
		webrtc::I420Buffer::SetBlack (_i420Buffer);

		// update webrtc video frame
		_frame.reset (new webrtc::VideoFrame (_i420Buffer, rtc::Time32 (),
					  webrtc::Clock::GetRealTimeClock ()->CurrentNtpInMilliseconds (),
					  webrtc::kVideoRotation_0));

		return 0;
	}

	// Direct access to Frame Data Pointers
	const uint8_t* MutableDataY ()
	{
		return _i420Buffer->MutableDataY ();
	}
	unsigned int StrideY ()
	{
		return (unsigned int)_i420Buffer->StrideY ();
	}
	const uint8_t* MutableDataU ()
	{
		return _i420Buffer->MutableDataU ();
	}
	unsigned int StrideU ()
	{
		return (unsigned int)_i420Buffer->StrideU ();
	}
	const uint8_t* MutableDataV ()
	{
		return _i420Buffer->MutableDataV ();
	}
	unsigned int StrideV ()
	{
		return (unsigned int)_i420Buffer->StrideV ();
	}

private:
    rtc::scoped_refptr<webrtc::I420Buffer> _i420Buffer;
    std::unique_ptr<webrtc::VideoFrame> _frame;
};

 class CustomVideoCapturer : public rtc::AdaptedVideoTrackSource 
 {
 public:
    CustomVideoCapturer (int deviceId = 0) {}
    virtual ~CustomVideoCapturer () {}

    bool is_screencast () const override {return false;}
    void AddRef() const override {rtc::AtomicOps::Increment(&ref_count_);}
        rtc::RefCountReleaseStatus Release() const override {
        const int count = rtc::AtomicOps::Decrement(&ref_count_);
        if (count == 0) {
           return rtc::RefCountReleaseStatus::kDroppedLastRef;
        }
        return rtc::RefCountReleaseStatus::kOtherRefsRemained;
    }
    SourceState state() const override {return kLive;}
    bool remote() const override {return false;}
    absl::optional<bool> needs_denoising() const override {return false;}
    //Push customframe on wire
    void PushFrame (I420VideoFrame* frame, int w, int h) { OnFrame (*(frame->GetImpl ()));}

 private:
    mutable volatile int ref_count_;

 };


#endif  // EXAMPLES_UNITYPLUGIN_CUSTOM_VIDEO_CAPTURE_H_
