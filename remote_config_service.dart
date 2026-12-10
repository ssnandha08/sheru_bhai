import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:flutter/foundation.dart';
import 'package:google_mobile_ads/google_mobile_ads.dart';

/// Fetches dynamic remote configuration from Firestore on startup:
/// - /config/payment -> activeUpiId
/// - /config/ads     -> admobAppId, rewardedAdUnitId
/// Then initializes Google Mobile Ads SDK.
class RemoteConfigService extends ChangeNotifier {
  final FirebaseFirestore _db = FirebaseFirestore.instance;

  String activeUpiId = '';
  String admobAppId = '';
  String rewardedAdUnitId = 'ca-app-pub-3940256099942544/5224354917'; // fallback test ID
  bool isInitialized = false;

  Future<void> initialize() async {
    try {
      final paymentSnap = await _db.collection('config').doc('payment').get();
      if (paymentSnap.exists) {
        activeUpiId = (paymentSnap.data()?['activeUpiId'] as String?)?.trim() ?? '';
      }

      final adsSnap = await _db.collection('config').doc('ads').get();
      if (adsSnap.exists) {
        admobAppId = (adsSnap.data()?['admobAppId'] as String?)?.trim() ?? '';
        final remoteUnit = (adsSnap.data()?['rewardedAdUnitId'] as String?)?.trim();
        if (remoteUnit != null && remoteUnit.isNotEmpty) {
          rewardedAdUnitId = remoteUnit;
        }
      }
    } catch (_) {
      // Proceed gracefully with defaults if offline
    }

    if (!kIsWeb) {
      await MobileAds.instance.initialize();
    }

    isInitialized = true;
    notifyListeners();
  }
}
