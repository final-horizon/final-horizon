using System.Numerics;
using System.Collections.Generic;
using Content.Shared._CE.DayCycle;
using Content.Shared.Light.Components;
using Robust.Client.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client.Overlays;

public sealed partial class StencilOverlay
{
    [Dependency] private readonly IMapManager _mapManager = default!;
    private static readonly ProtoId<ShaderPrototype> CloudStencilMaskShader = "StencilMask";
    private static readonly ProtoId<ShaderPrototype> CloudStencilDrawShader = "StencilDraw";
    private List<Entity<MapGridComponent>> _grids = new();
    private IRenderTexture? _blep;

    private void DrawCloudShadows(in OverlayDrawArgs args, CP14CloudShadowsComponent cloudComp, Matrix3x2 invMatrix)
    {
        var worldHandle = args.WorldHandle;
        var mapId = args.MapId;
        var worldAABB = args.WorldAABB;
        var worldBounds = args.WorldBounds;
        var position = args.Viewport.Eye?.Position.Position ?? Vector2.Zero;

        if (_blep?.Texture.Size != args.Viewport.Size)
        {
            _blep?.Dispose();
            _blep = IoCManager.Resolve<IClyde>().CreateRenderTarget(
                args.Viewport.Size,
                new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb),
                name: "cloud-shadow-stencil");
        }

        // Mark the tiles that clouds must NOT cover
        worldHandle.RenderInRenderTarget(_blep!, () =>
        {
            var xformQuery = _entManager.GetEntityQuery<TransformComponent>();
            _grids.Clear();
            _mapManager.FindGridsIntersecting(mapId, worldAABB, ref _grids);

            foreach (var grid in _grids)
            {
                var matrix = _transform.GetWorldMatrix(grid, xformQuery);
                worldHandle.SetTransform(Matrix3x2.Multiply(matrix, invMatrix));

                _entManager.TryGetComponent<RoofComponent>(grid.Owner, out var roofComp);

                foreach (var tile in grid.Comp.GetTilesIntersecting(worldAABB))
                {
                    if (_weather.CanWeatherAffect((grid.Owner, grid.Comp, roofComp), tile))
                        continue;

                    var gridTile = new Box2(tile.GridIndices * grid.Comp.TileSize,
                        (tile.GridIndices + Vector2i.One) * grid.Comp.TileSize);

                    worldHandle.DrawRect(gridTile, Color.White);
                }
            }
        }, Color.Transparent);

        // Apply the mask (Mask shader here, not Draw)
        worldHandle.SetTransform(Matrix3x2.Identity);
        worldHandle.UseShader(_protoManager.Index(CloudStencilMaskShader).Instance());
        worldHandle.DrawTextureRect(_blep!.Texture, worldBounds);

        var curTime = _timing.RealTime;
        var sprite = _sprite.GetFrame(new SpriteSpecifier.Texture(new ResPath(cloudComp.ParallaxPath)), curTime);

        // Draw the clouds everywhere outside the mask
        worldHandle.UseShader(_protoManager.Index(CloudStencilDrawShader).Instance());
        _parallax.DrawParallax(worldHandle, worldAABB, sprite, curTime, position, cloudComp.CloudSpeed,
            modulate: Color.White.WithAlpha(cloudComp.Alpha), scale: cloudComp.Scale);

        worldHandle.SetTransform(Matrix3x2.Identity);
        worldHandle.UseShader(null);
    }
}