import 'dart:async';
import 'package:cloud_firestore/cloud_firestore.dart';
import 'package:firebase_auth/firebase_auth.dart';
import 'package:flutter/foundation.dart';
import 'package:google_mobile_ads/google_mobile_ads.dart';
import 'package:url_launcher/url_launcher.dart';

import '../models/shop_models.dart';

class EconomyService extends ChangeNotifier {
  final FirebaseFirestore _db = FirebaseFirestore.instance;
  final FirebaseAuth _auth = FirebaseAuth.instance;

  int coinsBalance = 0;
  List<String> unlockedItems = [];
  String equippedTheme = 'theme_classic';

  RewardedAd? _rewardedAd;
  String _lastAdUnitId = '';
  bool isAdReady = false;

  StreamSubscription<DocumentSnapshot<Map<String, dynamic>>>? _walletSub;

  EconomyService() {
    _listenWallet();
  }

  String get _uid => _auth.currentUser?.uid ?? '';

  void _listenWallet() {
    _auth.authStateChanges().listen((user) {
      _walletSub?.cancel();
      if (user == null) return;
      _walletSub = _db.collection('users').doc(user.uid).snapshots().listen((snap) {
        final data = snap.data();
        if (data == null) return;
        coinsBalance = (data['coinsBalance'] as num?)?.toInt() ?? 0;
        unlockedItems = List<String>.from(data['unlockedItems'] ?? []);
        isBanned = data['isBanned'] == true;
        equippedTheme = (data['equippedTheme'] as String?) ?? 'theme_classic';
        notifyListeners();
      });
    });
  }

  bool isBanned = false;

  /// Reads the UPI ID fresh from the server and opens the UPI app.
  /// Returns the txRef, or null. No coins are added here.
  Future<String?> startUpiPayment(UpiCoinBundle bundle) async {
    final snap = await _db.collection('config').doc('payment')
        .get(const GetOptions(source: Source.server));
    final upiId = (snap.data()?['activeUpiId'] as String?)?.trim() ?? '';
    if (_uid.isEmpty || upiId.isEmpty) return null;
    final txRef = 'CHESS${DateTime.now().millisecondsSinceEpoch}';
    final uri = Uri(scheme: 'upi', host: 'pay', query: [
      'pa=$upiId', 'pn=Chess%20Arena', 'tr=$txRef', 'tn=$txRef',
      'am=${bundle.amountInr.toStringAsFixed(2)}', 'cu=INR',
    ].join('&'));
    final ok = await launchUrl(uri, mode: LaunchMode.externalApplication);
    return ok ? txRef : null;
  }

  Future<void> submitPayment(UpiCoinBundle b, String txRef, String utr) =>
      _db.collection('purchase_logs').doc(txRef).set({
        'uid': _uid, 'utr': utr, 'amountInr': b.amountInr,
        'coinsAwarded': b.coinsToAward, 'status': 'pending',
        'createdAt': FieldValue.serverTimestamp(),
      });

  Future<bool> purchaseItem(ShopItem item) async {
    if (_uid.isEmpty) return false;
    if (unlockedItems.contains(item.id)) return true;

    final userRef = _db.collection('users').doc(_uid);
    try {
      return await _db.runTransaction<bool>((tx) async {
        final snap = await tx.get(userRef);
        final current = (snap.data()?['coinsBalance'] as num?)?.toInt() ?? 0;
        if (current < item.coinPrice) return false;

        tx.update(userRef, {
          'coinsBalance': FieldValue.increment(-item.coinPrice),
          'unlockedItems': FieldValue.arrayUnion([item.id]),
        });
        return true;
      });
    } catch (_) {
      return false;
    }
  }

  Future<void> equipTheme(String themeId) async {
    if (_uid.isEmpty || !unlockedItems.contains(themeId)) return;
    await _db.collection('users').doc(_uid).update({'equippedTheme': themeId});
  }

  void loadRewardedAd(String adUnitId) {
    if (kIsWeb || adUnitId.isEmpty) return;
    _lastAdUnitId = adUnitId;
    RewardedAd.load(
      adUnitId: adUnitId,
      request: const AdRequest(),
      rewardedAdLoadCallback: RewardedAdLoadCallback(
        onAdLoaded: (ad) {
          _rewardedAd = ad;
          isAdReady = true;
          notifyListeners();
        },
        onAdFailedToLoad: (_) {
          _rewardedAd = null;
          isAdReady = false;
          notifyListeners();
        },
      ),
    );
  }

  Future<bool> showRewardedAdForCoins() async {
    if (kIsWeb || _rewardedAd == null) return false;
    final completer = Completer<bool>();

    _rewardedAd!.fullScreenContentCallback = FullScreenContentCallback(
      onAdDismissedFullScreenContent: (ad) {
        ad.dispose();
        _rewardedAd = null;
        isAdReady = false;
        loadRewardedAd(_lastAdUnitId);
        if (!completer.isCompleted) completer.complete(false);
      },
      onAdFailedToShowFullScreenContent: (ad, _) {
        ad.dispose();
        _rewardedAd = null;
        isAdReady = false;
        loadRewardedAd(_lastAdUnitId);
        if (!completer.isCompleted) completer.complete(false);
      },
    );

    _rewardedAd!.show(
      onUserEarnedReward: (_, __) async {
        if (_uid.isNotEmpty) {
          await _db.collection('users').doc(_uid).update({
            'coinsBalance': FieldValue.increment(10),
          });
        }
        if (!completer.isCompleted) completer.complete(true);
      },
    );

    return completer.future;
  }

  @override
  void dispose() {
    _walletSub?.cancel();
    _rewardedAd?.dispose();
    super.dispose();
  }
}
