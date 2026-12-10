import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../models/shop_models.dart';
import '../services/economy_service.dart';

class ShopScreen extends StatelessWidget {
  const ShopScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final economy = context.watch<EconomyService>();

    return Scaffold(
      appBar: AppBar(
        title: const Text('Shop & Dynamic UPI'),
        actions: [
          Padding(
            padding: const EdgeInsets.only(right: 16),
            child: Center(
              child: Text(
                '${economy.coinsBalance} Coins',
                style: const TextStyle(fontWeight: FontWeight.bold, color: Colors.amber),
              ),
            ),
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Card(
            color: Colors.amber.withValues(alpha: 0.12),
            child: ListTile(
              leading: const Icon(Icons.ondemand_video, color: Colors.amber, size: 32),
              title: const Text('Watch Ad for +10 Coins'),
              subtitle: const Text('Voluntary rewarded video (no ads during matches)'),
              trailing: FilledButton(
                onPressed: () async {
                  final ok = await economy.showRewardedAdForCoins();
                  if (context.mounted) {
                    ScaffoldMessenger.of(context).showSnackBar(
                      SnackBar(
                        content: Text(ok ? '+10 Coins added!' : 'Ad not ready yet.'),
                      ),
                    );
                  }
                },
                child: const Text('Watch'),
              ),
            ),
          ),
          const SizedBox(height: 16),
          const Text('Buy Coins via UPI (GPay / PhonePe / Paytm)',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
          const SizedBox(height: 8),
          Row(
            children: ShopCatalog.upiBundles.map((b) {
              return Expanded(
                child: Card(
                  child: InkWell(
                    onTap: () async {
                      final txRef = await economy.startUpiPayment(b);
                      if (!context.mounted) return;
                      if (txRef == null) {
                        ScaffoldMessenger.of(context).showSnackBar(
                          const SnackBar(content: Text('Could not open a UPI app.')));
                        return;
                      }
                      var utr = '';
                      final send = await showDialog<bool>(
                        context: context,
                        barrierDismissible: false,
                        builder: (c) => AlertDialog(
                          title: const Text('Paid? Enter the 12-digit UTR'),
                          content: TextField(
                            keyboardType: TextInputType.number,
                            maxLength: 12,
                            onChanged: (v) => utr = v.trim()),
                          actions: [
                            TextButton(onPressed: () => Navigator.pop(c, false), child: const Text('I did not pay')),
                            FilledButton(onPressed: () => Navigator.pop(c, true), child: const Text('Submit')),
                          ],
                        ),
                      );
                      if (send != true || !context.mounted) return;
                      final valid = RegExp(r'^\d{12}$').hasMatch(utr);
                      if (valid) await economy.submitPayment(b, txRef, utr);
                      if (!context.mounted) return;
                      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
                        content: Text(valid
                            ? 'Sent. Coins arrive after approval.'
                            : 'Invalid UTR. Nothing was submitted.')));
                    },
                    child: Padding(
                      padding: const EdgeInsets.all(12),
                      child: Column(
                        children: [
                          Text(b.title, textAlign: TextAlign.center, style: const TextStyle(fontWeight: FontWeight.bold)),
                          const SizedBox(height: 6),
                          Text('₹${b.amountInr.toStringAsFixed(0)}', style: const TextStyle(color: Colors.greenAccent)),
                        ],
                      ),
                    ),
                  ),
                ),
              );
            }).toList(),
          ),
          const SizedBox(height: 20),
          const Text('2D Board Themes (25 Styles)', style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
          const SizedBox(height: 8),
          ...ShopCatalog.themes.map((item) {
            final unlocked = economy.unlockedItems.contains(item.id) || item.isFreeDefault;
            final equipped = economy.equippedTheme == item.id;
            return ListTile(
              leading: CircleAvatar(backgroundColor: item.primaryColor),
              title: Text(item.name),
              subtitle: Text(item.isFreeDefault
                  ? 'Free Default'
                  : '${item.coinPrice} Coins (₹${item.inrEquivalent.toStringAsFixed(0)})'),
              trailing: unlocked
                  ? OutlinedButton(
                      onPressed: equipped ? null : () => economy.equipTheme(item.id),
                      child: Text(equipped ? 'Equipped' : 'Equip'),
                    )
                  : FilledButton(
                      onPressed: () => economy.purchaseItem(item),
                      child: Text('${item.coinPrice}'),
                    ),
            );
          }),
          const SizedBox(height: 20),
          const Text('Profile Frames & Cosmetics (< ₹20)', style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
          const SizedBox(height: 8),
          ...ShopCatalog.profileItems.map((item) {
            final unlocked = economy.unlockedItems.contains(item.id);
            return ListTile(
              leading: Icon(item.icon ?? Icons.palette, color: item.primaryColor),
              title: Text(item.name),
              subtitle: Text('${item.coinPrice} Coins (₹${item.inrEquivalent.toStringAsFixed(0)})'),
              trailing: unlocked
                  ? const Chip(label: Text('Owned'))
                  : FilledButton(
                      onPressed: () => economy.purchaseItem(item),
                      child: Text('${item.coinPrice}'),
                    ),
            );
          }),
        ],
      ),
    );
  }
}
