using System;
using UnityEngine;

namespace Sheru.Core
{
    // ------------------------------------------------------------------
    // Shared game events (structs = zero-alloc when published by value).
    // Any assembly may raise/subscribe these via EventBus.
    // ------------------------------------------------------------------

    public struct GameStateChangedEvent
    {
        public GameState Previous;
        public GameState Current;
    }

    public struct GameSavedEvent
    {
        public int Slot;
        public long TimestampUtcTicks;
    }

    public struct GameLoadedEvent
    {
        public int Slot;
    }

    public struct SettingsChangedEvent
    {
        public string Key; // which setting changed, e.g. "graphicsPreset"
    }

    public struct DeviceTierDetectedEvent
    {
        public DeviceTier Tier;
    }

    // --- Player ---
    public struct PlayerSpawnedEvent
    {
        public int ViewId; // gameplay object id
    }

    public struct PlayerHealthChangedEvent
    {
        public float Current;
        public float Max;
    }

    public struct PlayerDiedEvent { }

    public struct EnergyChangedEvent
    {
        public float Current;
        public float Max;
    }

    public struct AvatarChangedEvent
    {
        public string AvatarId;
    }

    public struct AbilityTriggeredEvent
    {
        public string AbilityId;
        public float CooldownRemaining;
    }

    // --- Missions (detailed mission events live in Sheru.Missions; these are core HUD hooks) ---
    public struct MissionStateChangedEvent
    {
        public string MissionId;
        public string State;      // Locked/Available/Active/Completed/Failed
    }

    public struct ObjectiveUpdatedEvent
    {
        public string MissionId;
        public string ObjectiveText;
        public float DistanceMeters; // < 0 = no distance
    }

    // --- Money / economy ---
    public struct MoneySpentEvent
    {
        public long Amount;        // hidden "spent" counter (section 5)
        public long TotalSpent;
    }

    public struct LionCoinsChangedEvent
    {
        public int Delta;
        public int Balance;
    }

    // --- Wanted (detailed police events live in Sheru.Wanted) ---
    public struct WantedLevelChangedEvent
    {
        public int PreviousStars;
        public int NewStars;
    }

    // --- World ---
    public struct ChunkLoadStateChangedEvent
    {
        public string ChunkId;
        public bool Loaded;
    }

    public struct TimeOfDayChangedEvent
    {
        public float Hours24;      // 0..24
        public bool IsNight;
    }

    public struct WeatherChangedEvent
    {
        public WeatherKind Weather;
    }

    public enum WeatherKind { Clear, Rain, Fog, Storm, Sandstorm }

    // --- Audio ---
    public struct MusicLayerEvent
    {
        public string Layer;       // "calm" | "chase" | "combat"
        public float TargetWeight; // 0..1 crossfade target
    }

    public struct RadioStationChangedEvent
    {
        public int StationIndex;
        public string StationName;
    }

    // --- UI ---
    public struct ToastRequestedEvent
    {
        public string MessageKey;  // localization key
        public float Duration;
    }

    public struct PhoneCallEvent
    {
        public string NpcId;
        public string MissionId;
    }

    // --- Combat (raised by Combat assembly, consumed by Player/UI) ---
    public struct MeleeHitEvent
    {
        public int Damage;
        public Vector3 Position;
        public bool IsCritical;
        public bool TargetIsPlayer;
    }

    /// <summary>Any ability with a spherical effect (roar, slam, hack…). Combat/world react.</summary>
    public struct AreaAbilityEvent
    {
        public string AbilityId;
        public Vector3 Position;
        public float Radius;
        public float Duration;
        public float Power;
    }

    // --- Vehicles ---
    public struct VehicleStateChangedEvent
    {
        public bool Entered;
        public string VehicleId;
        public int SeatIndex; // 0 = driver
    }

    public struct StuntScoreEvent
    {
        public string StuntType; // flip, spin, jump
        public int Points;
    }

    // --- Enemy AI ---
    public struct EnemyDiedEvent
    {
        public string EnemyId;
        public string Archetype;
        public Vector3 Position;
        public bool ByPlayer;
    }

    public struct EnemyStunnedEvent
    {
        public string EnemyId;
        public float Duration;
    }

    /// <summary>Any system may request camera shake; PlayerCamera listens (no cross-refs).</summary>
    public struct CameraShakeEvent
    {
        public float Amount;
    }

    // --- Map / travel (section 3) ---
    public struct WaypointSetEvent
    {
        public Vector3 Position;
        public bool Cleared;
    }

    public struct FastTravelDiscoveredEvent
    {
        public string PointId;
        public string DisplayName;
    }

    public struct FastTravelUsedEvent
    {
        public string PointId;
    }

    // --- Mission detail events (detailed listeners in Missions/UI assemblies) ---
    public struct MissionStartedEvent
    {
        public string MissionId;
        public string Title;
        public string GiverNpcId;
    }

    public struct MissionCompletedEvent
    {
        public string MissionId;
        public string Title;
    }

    public struct MissionFailedEvent
    {
        public string MissionId;
        public string Reason;
    }

    /// <summary>Reward grants as primitives so ANY assembly can react (section 6 unlocks).</summary>
    public struct MissionRewardGrantedEvent
    {
        public string MissionId;
        public int LionCoins;
        public int Xp;
        public int SkillPoints;
        public int RelationshipPoints;
        public string RelationshipNpcId;
        public string UnlockVehicleId;
        public string UnlockAvatarId;
        public string UnlockFastTravelId;
        public string UnlockMissionId;
    }

    public struct DialogueRequestEvent
    {
        public string NpcId;
        public string MissionId; // empty = just chat
    }

    public struct RelationshipChangedEvent
    {
        public string NpcId;
        public int Level;       // RelationshipLevel as int
        public int Points;
    }

    public struct ObjectiveAdvancedEvent
    {
        public string MissionId;
        public int ObjectiveIndex;
        public bool MissionCompleted;
    }
}
