#if UNITY_5_3_OR_NEWER
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RendererUtils;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace StrikeZero.Presentation
{
    /// <summary>
    /// Single-pass URP ScriptableRendererFeature drawing smooth distance-adaptive outlines
    /// across the dedicated "Mecha" layer — zero per-part inverted-hull Draw Call bloat!
    /// </summary>
    public sealed class MechaOutlineFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public sealed class Settings
        {
            public LayerMask mechaLayer = ~0;
            public Material outlineMaterial;
            public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingOpaques;
        }

        public Settings settings = new Settings();
        private OutlinePass _pass;

        public override void Create()
        {
            _pass = new OutlinePass(settings);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (settings.outlineMaterial == null) return;
            renderer.EnqueuePass(_pass);
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            private readonly Settings _settings;
            private readonly ShaderTagId _tag = new ShaderTagId("UniversalForward");

            public OutlinePass(Settings settings)
            {
                _settings = settings;
                renderPassEvent = settings.passEvent;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resourceData = frameData.Get<UniversalResourceData>();
                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();

                var desc = new RendererListDesc(_tag, renderingData.cullResults, cameraData.camera)
                {
                    overrideMaterial = _settings.outlineMaterial,
                    renderQueueRange = RenderQueueRange.opaque,
                    layerMask = _settings.mechaLayer,
                    sortingCriteria = SortingCriteria.CommonOpaque
                };

                using var builder = renderGraph.AddRasterRenderPass<PassData>("MechaSinglePassOutline", out var passData);
                passData.RendererList = renderGraph.CreateRendererList(desc);
                builder.UseRendererList(passData.RendererList);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture);
                builder.SetRenderFunc((PassData data, RasterGraphContext ctx) =>
                {
                    ctx.cmd.DrawRendererList(data.RendererList);
                });
            }

            private sealed class PassData { public RendererListHandle RendererList; }
        }
    }
}
#endif
