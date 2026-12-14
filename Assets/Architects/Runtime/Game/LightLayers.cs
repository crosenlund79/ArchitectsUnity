using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Architects.Game
{
    /// <summary>Each hunter has a rendering layer of their own, so a flashlight neither burns out nor is blocked by the body holding it.</summary>
    static class LightLayers
    {
        const uint World = 1, Everyone = 0b11110;
        static uint Own(int hunter) => 1u << (hunter + 1);
        public static void Body(Renderer r, int hunter) => r.renderingLayerMask = Own(hunter);
        public static Light LightAll(this Light l) { var d = l.GetUniversalAdditionalLightData(); d.renderingLayers = World | Everyone; return l; }
        public static void Torch(Light l, int hunter)
        {
            var d = l.GetUniversalAdditionalLightData(); uint others = (World | Everyone) & ~Own(hunter); d.renderingLayers = others; d.customShadowLayers = true; d.shadowRenderingLayers = others;
        }
    }
}
