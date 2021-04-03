/*
 *  Copyright (c) 2017 The WebRTC project authors. All Rights Reserved.
 *
 *  Use of this source code is governed by a BSD-style license
 *  that can be found in the LICENSE file in the root of the source
 *  tree. An additional intellectual property rights grant can be found
 *  in the file PATENTS.  All contributing project authors may
 *  be found in the AUTHORS file in the root of the source tree.
 */

#include "examples/unityplugin/unity_plugin_apis.h"

#include <map>
#include <string>

#include "examples/unityplugin/simple_peer_connection.h"

namespace
{
	static int g_peer_connection_id = 1;
	static std::map<int, rtc::scoped_refptr<SimplePeerConnection>> g_peer_connection_map;
	static std::map<int, std::unique_ptr<I420VideoFrame>> g_andyFrames;
}  // namespace

int CreatePeerConnection(const char** turn_urls,
                         const int no_of_urls,
                         const char* username,
                         const char* credential,
                         bool mandatory_receive_video,
                         const uint8_t* managedPointer) {
  g_peer_connection_map[g_peer_connection_id] =
      new rtc::RefCountedObject<SimplePeerConnection>((uint8_t*)managedPointer);

  if (!g_peer_connection_map[g_peer_connection_id]->InitializePeerConnection(
          turn_urls, no_of_urls, username, credential, mandatory_receive_video))
    return -1;

  return g_peer_connection_id++;
}

bool ClosePeerConnection(int peer_connection_id) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->DeletePeerConnection();
  g_peer_connection_map.erase(peer_connection_id);
  return true;
}

bool AddStream(int peer_connection_id, bool audio_only) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->AddStreams(audio_only);
  return true;
}

bool AddDataChannel(int peer_connection_id) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  return g_peer_connection_map[peer_connection_id]->CreateDataChannel();
}

bool CreateOffer(int peer_connection_id) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  return g_peer_connection_map[peer_connection_id]->CreateOffer();
}

bool CreateAnswer(int peer_connection_id) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  return g_peer_connection_map[peer_connection_id]->CreateAnswer();
}

bool SendDataViaDataChannel(int peer_connection_id, const char* data) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  std::string s(data);
  g_peer_connection_map[peer_connection_id]->SendDataViaDataChannel(s);

  return true;
}

bool SetAudioControl(int peer_connection_id, bool is_mute, bool is_record) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->SetAudioControl(is_mute,
                                                             is_record);
  return true;
}

bool SetRemoteDescription(int peer_connection_id,
                          const char* type,
                          const char* sdp) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  return g_peer_connection_map[peer_connection_id]->SetRemoteDescription(type,
                                                                         sdp);
}

bool AddIceCandidate(const int peer_connection_id,
                     const char* candidate,
                     const int sdp_mlineindex,
                     const char* sdp_mid) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  return g_peer_connection_map[peer_connection_id]->AddIceCandidate(
      candidate, sdp_mlineindex, sdp_mid);
}

// Register callback functions.
bool RegisterOnLocalI420FrameReady(int peer_connection_id,
                                   I420FRAMEREADY_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnLocalI420FrameReady(
      callback);
  return true;
}

bool RegisterOnRemoteI420FrameReady(int peer_connection_id,
                                    I420FRAMEREADY_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnRemoteI420FrameReady(
      callback);
  return true;
}

bool RegisterOnLocalDataChannelReady(int peer_connection_id,
                                     LOCALDATACHANNELREADY_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnLocalDataChannelReady(
      callback);
  return true;
}

bool RegisterOnDataFromDataChannelReady(
    int peer_connection_id,
    DATAFROMEDATECHANNELREADY_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnDataFromDataChannelReady(
      callback);
  return true;
}

bool RegisterOnFailure(int peer_connection_id, FAILURE_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnFailure(callback);
  return true;
}

bool RegisterOnAudioBusReady(int peer_connection_id,
                             AUDIOBUSREADY_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnAudioBusReady(callback);
  return true;
}

// Singnaling channel related functions.
bool RegisterOnLocalSdpReadytoSend(int peer_connection_id,
                                   LOCALSDPREADYTOSEND_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnLocalSdpReadytoSend(
      callback);
  return true;
}

bool RegisterOnLocalSdpWithIceReadytoSend (
	int peer_connection_id,
	LOCALSDPREADYTOSEND_CALLBACK callback)
{
	if (!g_peer_connection_map.count (peer_connection_id))
		return false;

	g_peer_connection_map[peer_connection_id]
		->RegisterOnLocalSdpWithIceReadytoSend (callback);
	return true;
}

bool RegisterOnIceCandiateReadytoSend(
    int peer_connection_id,
    ICECANDIDATEREADYTOSEND_CALLBACK callback) {
  if (!g_peer_connection_map.count(peer_connection_id))
    return false;

  g_peer_connection_map[peer_connection_id]->RegisterOnIceCandiateReadytoSend(
      callback);
  return true;
}

bool RegisterOnIceConnectionStateChange (
	int peer_connection_id,
	ICECONNECTIONSTATECHANGE_CALLBACK callback)
{
	if (!g_peer_connection_map.count (peer_connection_id))
		return false;

	g_peer_connection_map[peer_connection_id]->RegisterOnIceConnectionStateChange (
		callback);
	return true;
}

// Custom Video Capture Code
// Initialize a VideoFrame format.
bool InitializeVideoStreamingService (int w, int h, int trackId)
{
	g_andyFrames[trackId] =
		std::unique_ptr<I420VideoFrame> (new I420VideoFrame (w, h));
	return true;
}

// Pointer webrtc frame.
const uint8_t* MutableDataY (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return nullptr;
	return g_andyFrames[trackId]->MutableDataY ();
}

unsigned int StrideY (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return 0;
	return g_andyFrames[trackId]->StrideY ();
}

const uint8_t* MutableDataU (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return nullptr;
	return g_andyFrames[trackId]->MutableDataU ();
}

unsigned int StrideU (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return 0;
	return g_andyFrames[trackId]->StrideU ();
}

const uint8_t* MutableDataV (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return nullptr;
	return g_andyFrames[trackId]->MutableDataV ();
}

unsigned int StrideV (int trackId)
{
	if (!g_andyFrames.count (trackId))
		return 0;
	return g_andyFrames[trackId]->StrideU ();
}

// Push a frame on the wire
void PushFrame (int peer_connection_id, int trackId)
{
	if (!g_peer_connection_map.count (peer_connection_id))
		return;
	if (!g_andyFrames.count (trackId))
		return;
	g_peer_connection_map[peer_connection_id]->PushFrame (
		g_andyFrames[trackId].get (), trackId);
}

void PushAudioSample (int peer_connection_id, short* data, int nbFrames, int samplingFreqHz, int nChannels){
        if (!g_peer_connection_map.count (peer_connection_id))
                return;
        g_peer_connection_map[peer_connection_id]->PushAudioSample (
                data, nbFrames, samplingFreqHz, nChannels);

}

/*enum LoggingSeverity {
  LS_SENSITIVE,
  LS_VERBOSE,
  LS_INFO,
  LS_WARNING,
  LS_ERROR,
  LS_NONE,
  INFO = LS_INFO,
  WARNING = LS_WARNING,
  LERROR = LS_ERROR
};*/
// Logging, -1 to stop logging
void EnableLogging (int log_level)
{
	if (log_level >= 0)
	{
		rtc::LogMessage::LogToDebug ((rtc::LoggingSeverity)log_level);
	}
	else
	{
		rtc::LogMessage::LogToDebug (rtc::LS_NONE);
	}
}
