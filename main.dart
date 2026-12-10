import 'package:firebase_core/firebase_core.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'firebase_options.dart';
import 'services/auth_service.dart';
import 'services/economy_service.dart';
import 'services/matchmaking_service.dart';
import 'services/remote_config_service.dart';
import 'services/social_service.dart';
import 'screens/splash_screen.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();

  final webOptions = DefaultFirebaseOptions.currentPlatform;
  if (webOptions != null) {
    await Firebase.initializeApp(options: webOptions);
  } else {
    // Android: reads android/app/google-services.json automatically
    await Firebase.initializeApp();
  }

  runApp(const ChessArenaApp());
}

class ChessArenaApp extends StatelessWidget {
  const ChessArenaApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => RemoteConfigService()),
        ChangeNotifierProvider(create: (_) => AuthService()),
        ChangeNotifierProvider(create: (_) => EconomyService()),
        ChangeNotifierProvider(create: (_) => MatchmakingService()),
        ChangeNotifierProvider(create: (_) => SocialService()),
      ],
      child: MaterialApp(
        title: 'Chess Arena',
        debugShowCheckedModeBanner: false,
        theme: ThemeData(
          colorScheme: ColorScheme.fromSeed(
            seedColor: const Color(0xFF1E88E5),
            brightness: Brightness.dark,
          ),
          useMaterial3: true,
        ),
        home: const SplashScreen(),
      ),
    );
  }
}
