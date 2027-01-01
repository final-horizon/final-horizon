using Content.Shared._RMC14.Weapons.Ranged.Ammo;
using Content.Shared.Projectiles;
using Robust.Shared.Random;

namespace Content.Shared._RMC14.Weapons.Ranged;

public sealed partial class BulletholeSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private IRobustRandom _random = default!;

    private const int MaxBulletholeState = 10;
    private const int MaxBulletholeCount = 24;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BulletholeGeneratorComponent, ProjectileHitEvent>(OnProjectileHit);
    }

    private void OnProjectileHit(Entity<BulletholeGeneratorComponent> ent, ref ProjectileHitEvent args)
    {
        if (!TryComp<BulletholeComponent>(args.Target, out var hole) ||
            !TryComp<AppearanceComponent>(args.Target, out var appearance))
        {
            return;
        }

        hole.BulletholeCount++;

        if (hole.BulletholeState < 1 || hole.BulletholeState > MaxBulletholeState)
            hole.BulletholeState = _random.Next(1, MaxBulletholeState + 1);

        var count = Math.Min(hole.BulletholeCount, MaxBulletholeCount);
        var state = $"bhole_{hole.BulletholeState}_{count}";

        _appearance.SetData(args.Target, BulletholeVisuals.State, state, appearance);
        Dirty(args.Target, hole);
    }
}
