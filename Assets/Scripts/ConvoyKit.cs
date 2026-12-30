using UnityEngine;

namespace Strait
{
    // Built from the existing meshes and animation rigs in AgentScripts/ConvoyBake.
    // Nothing here is a hit box or a new authoritative source of unit state.
    [PreferBinarySerialization]
    public sealed class ConvoyKit : ScriptableObject
    {
        [System.Serializable] public sealed class Vehicle {
            public Mesh body,head,gun;
            public Vector3 pivot;
            public Vector3[] ports;
        }
        [System.Serializable] public sealed class Infantry {
            public const int Stand=0,Aim=1,Kick=2,Run=6,Frames=22;
            public Mesh[] poses;
            public Vector3[] muzzle;
            public float stepLength;
        }
        public Vehicle lancer,boreal,kite,volley;
        public Infantry rifle,grenadier;
        public Mesh stamp;
        public Material contact;
    }
}
