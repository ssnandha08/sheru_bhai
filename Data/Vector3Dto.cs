using System;
using UnityEngine;

namespace Sheru.Data
{
    /// <summary>
    /// Plain-vector DTO (UnityEngine.Vector3 serializes, but DTO keeps save/content
    /// independent of engine types where needed). Lives in Data so EVERY assembly —
    /// including Data itself (MissionData.locations) — can use it without cycles.
    /// </summary>
    [Serializable]
    public class Vector3Dto
    {
        public float x, y, z;
        public static Vector3Dto From(Vector3 v) => new Vector3Dto { x = v.x, y = v.y, z = v.z };
        public Vector3 ToVector3() => new Vector3(x, y, z);
    }
}
