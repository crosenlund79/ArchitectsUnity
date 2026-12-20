using System;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>One illustrated figure: both prints, the card cut to its outline, and a portrait from the same drawing.</summary>
    [Serializable] public struct Token { public string Name; public Texture2D Front, Back, Portrait; public Mesh Mesh; public float Foot, Height; }
}
