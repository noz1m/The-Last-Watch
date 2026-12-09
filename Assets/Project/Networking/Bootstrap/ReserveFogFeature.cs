using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace TheLastWatch.Networking.Bootstrap
{
    public sealed class ReserveFogFeature : ScriptableRendererFeature
    {
        // Assign ReserveVolumetricFog.shader here on ReserveForwardRenderer. Both reserve
        // cameras use this renderer. The portrait cameras and editor previews skip the pass.
        [SerializeField] private Shader fogShader;
        private Material material;
        private FogPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = fogShader ? CoreUtils.CreateEngineMaterial(fogShader) : null;
            pass = new FogPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var fog = ReserveFog.Active;
            if (!material || !fog || fog.Strength <= .0001f || !fog.Affects(renderingData.cameraData.camera)) return;
            pass.Material = material;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        private sealed class FogPass : ScriptableRenderPass
        {
            private static readonly int Optics = Shader.PropertyToID("_ReserveFogOptics");
            private static readonly int Tint = Shader.PropertyToID("_ReserveFogTint");
            private readonly MaterialPropertyBlock properties = new();
            internal Material Material;

            private sealed class PassData
            {
                public Material Material;
                public MaterialPropertyBlock Properties;
                public Vector4 Optics;
                public Color Tint;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var fog = ReserveFog.Active;
                var camera = frame.Get<UniversalCameraData>().camera;
                var resources = frame.Get<UniversalResourceData>();
                if (!fog || !resources.cameraDepthTexture.IsValid()) return;

                // Blend directly over the existing opaque color so no copy or intermediate
                // color texture is needed. Windows, rain and world-space monitor UI draw later.
                using var builder = graph.AddRasterRenderPass<PassData>("Reserve volumetric fog", out var data);
                data.Material = Material;
                data.Properties = properties;
                data.Optics = fog.Optics(camera);
                data.Tint = fog.ScatteringColor;
                builder.UseTexture(resources.cameraDepthTexture);
                if (resources.mainShadowsTexture.IsValid())
                    builder.UseTexture(resources.mainShadowsTexture);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData job, RasterGraphContext context) =>
                {
                    job.Properties.SetVector(Optics, job.Optics);
                    job.Properties.SetColor(Tint, job.Tint);
                    context.cmd.DrawProcedural(Matrix4x4.identity, job.Material, 0, MeshTopology.Triangles, 3, 1, job.Properties);
                });
            }
        }
    }
}
