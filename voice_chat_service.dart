import 'package:agora_rtc_engine/agora_rtc_engine.dart';
import 'package:flutter/foundation.dart';

class VoiceChatService extends ChangeNotifier {
  static const String _agoraAppId = 'YOUR_AGORA_APP_ID';

  RtcEngine? _engine;
  bool isJoined = false;
  bool isMuted = false;
  bool isDeafened = false;

  Future<void> joinChannel(String channelId) async {
    if (kIsWeb || _agoraAppId == 'YOUR_AGORA_APP_ID') return;

    _engine = createAgoraRtcEngine();
    await _engine!.initialize(const RtcEngineContext(appId: _agoraAppId));
    await _engine!.enableAudio();
    await _engine!.joinChannel(
      token: '',
      channelId: channelId,
      uid: 0,
      options: const ChannelMediaOptions(
        channelProfile: ChannelProfileType.channelProfileCommunication,
        clientRoleType: ClientRoleType.clientRoleBroadcaster,
      ),
    );
    isJoined = true;
    notifyListeners();
  }

  Future<void> toggleMute() async {
    isMuted = !isMuted;
    await _engine?.muteLocalAudioStream(isMuted);
    notifyListeners();
  }

  Future<void> toggleDeafen() async {
    isDeafened = !isDeafened;
    await _engine?.muteAllRemoteAudioStreams(isDeafened);
    notifyListeners();
  }

  @override
  Future<void> dispose() async {
    await _engine?.leaveChannel();
    await _engine?.release();
    super.dispose();
  }
}
