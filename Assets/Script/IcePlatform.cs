using UnityEngine;

[DisallowMultipleComponent]
public sealed class IcePlatform : MonoBehaviour
{
    [Min(.01f)] public float coastDeceleration = 2f;
    [Min(.01f)] public float chargeDeceleration = 3f;
    [Min(.01f)] public float steerAcceleration = 7f;
}
