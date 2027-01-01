using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace YourMoveStranger.Rendering
{
    /// <summary>
    /// Draws the outlines over the finished picture. It does the same as Unity's full-screen pass, but for less:
    /// the unsteady hand and the grain of the paper never change, so they are worked out only once for each picture size.
    /// It also prints straight onto a new sheet, while Unity's pass copies the whole picture first.
    /// </summary>
    public sealed class WoodcutOutlineFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material outline;

        private OutlinePass pass;

        public override void Create()
        {
            pass?.Dispose();
            pass = new OutlinePass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
            pass.ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // A camera that sees nothing has nothing to draw lines around. At the end of a match the room is switched off like that.
            bool seesNothing = renderingData.cameraData.camera.cullingMask == 0;

            if (outline != null && !seesNothing && renderingData.cameraData.cameraType is not (CameraType.Preview or CameraType.Reflection))
            {
                pass.Outline = outline;
                renderer.EnqueuePass(pass);
            }
        }

        protected override void Dispose(bool disposing)
        {
            pass?.Dispose();
            pass = null;
        }

        private sealed class OutlinePass : ScriptableRenderPass
        {
            /// <summary>The passes in WoodcutOutline.shader.</summary>
            private const int PrintPass = 0;
            private const int HandPass = 1;
            /// <summary>The screen, the mirror and the face at the end of a match. More sizes than this only come up while a window is resized.</summary>
            private const int MostSizes = 4;

            private static readonly int Picture = Shader.PropertyToID("_BlitTexture");
            private static readonly int ScaleBias = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int Hand = Shader.PropertyToID("_Hand");
            private static readonly Vector4 WholePicture = new Vector4(1f, 1f, 0f, 0f);
            private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();

            private readonly Dictionary<Vector2Int, RTHandle> hands = new Dictionary<Vector2Int, RTHandle>();
            private readonly ProfilingSampler handSampler = new ProfilingSampler("Woodcut Hand");

            private sealed class PassData
            {
                public TextureHandle Picture;
                public TextureHandle Hand;
                public Material Outline;
            }

            public Material Outline { get; set; }

            public OutlinePass()
            {
                profilingSampler = new ProfilingSampler("Woodcut Outline");
                // The picture is read as a texture, which the screen itself does not allow.
                requiresIntermediateTexture = true;
            }

            public void Dispose()
            {
                foreach (RTHandle hand in hands.Values)
                {
                    hand.Release();
                }

                hands.Clear();
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();

                if (resources.isActiveTargetBackBuffer)
                {
                    return;
                }

                TextureDesc sheet = renderGraph.GetTextureDesc(resources.activeColorTexture);
                sheet.name = "_WoodcutPrint";
                sheet.clearBuffer = false;
                TextureHandle print = renderGraph.CreateTexture(sheet);
                TextureHandle hand = GetHand(renderGraph, new Vector2Int(sheet.width, sheet.height));

                using IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(passName, out PassData data, profilingSampler);
                data.Picture = resources.activeColorTexture;
                data.Hand = hand;
                data.Outline = Outline;
                builder.UseTexture(data.Picture);
                builder.UseTexture(data.Hand);
                builder.UseTexture(resources.cameraDepthTexture);
                builder.UseTexture(resources.cameraNormalsTexture);
                builder.SetRenderAttachment(print, 0, AccessFlags.WriteAll);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    Block.Clear();
                    Block.SetTexture(Picture, data.Picture);
                    Block.SetTexture(Hand, data.Hand);
                    Draw(context.cmd, data.Outline, PrintPass);
                });
                // Whatever comes next goes on with the print.
                resources.cameraColor = print;
            }

            /// <summary>How the hand slips at every point of a picture, drawn when this size is needed for the first time.</summary>
            private TextureHandle GetHand(RenderGraph renderGraph, Vector2Int size)
            {
                if (hands.TryGetValue(size, out RTHandle known) && known.rt != null && known.rt.IsCreated())
                {
                    return renderGraph.ImportTexture(known);
                }

                if (known != null || hands.Count >= MostSizes)
                {
                    Dispose();
                }

                RTHandle hand = RTHandles.Alloc(size.x, size.y, GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Point, name: "_WoodcutHand");
                hand.rt.Create();
                hands.Add(size, hand);
                TextureHandle texture = renderGraph.ImportTexture(hand);

                using IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Woodcut Hand", out PassData data, handSampler);
                data.Outline = Outline;
                builder.SetRenderAttachment(texture, 0, AccessFlags.WriteAll);
                builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                {
                    Block.Clear();
                    Draw(context.cmd, data.Outline, HandPass);
                });
                return texture;
            }

            private static void Draw(RasterCommandBuffer commands, Material material, int shaderPass)
            {
                Block.SetVector(ScaleBias, WholePicture);
                commands.DrawProcedural(Matrix4x4.identity, material, shaderPass, MeshTopology.Triangles, 3, 1, Block);
            }
        }
    }
}
