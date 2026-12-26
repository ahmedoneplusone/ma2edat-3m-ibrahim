using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The gas stove along the front of the cart. Everything that takes time to cook stands on the same burner: the ful
    /// pot, the pans, the egg pot, the kettle and the spare kettle. One pipe runs behind them all and feeds them, and a
    /// burner is lit exactly while its pot is on the clock, so the fire says what is cooking. Art: Tools/art/gen_stove.py.
    /// </summary>
    public sealed partial class Game
    {
        const float BurnerW = 90f, BurnerH = 64.8f, BurnerRing = 8f;      // the ring of fire, in the burner's picture, from its middle
        const int FlameFrames = 6;
        const float FlameRate = 13f;

        sealed class Burner
        {
            public SpriteRenderer body, back, front;
            public float phase, grow;
        }

        Burner _teaBurner;
        readonly Dictionary<Cooker, Burner> _panBurners = new Dictionary<Cooker, Burner>();
        readonly Sprite[] _flameBack = new Sprite[FlameFrames], _flameFront = new Sprite[FlameFrames];

        void BuildStove()
        {
            for (int i = 0; i < FlameFrames; i++) { _flameBack[i] = Art("Kit/stove_back_" + i); _flameFront[i] = Art("Kit/stove_front_" + i); }
            // a run of gas pipe joins the two burners of each row
            Stretch(Spr(_kit, "Kit/stove_pipe", OStation - 4), (FriesX + FalafelX) / 2f, HobBack, FalafelX - FriesX, 9f);
            Stretch(Spr(_kit, "Kit/stove_pipe", OStation - 4), (EggX + TeaX) / 2f, HobFront, TeaX - EggX, 9f);
            foreach (var c in new[] { _boil, _fries, _taameya }) _panBurners[c] = MakeBurner(c.pot.sortingOrder);
            _teaBurner = MakeBurner(_kettle.sortingOrder);
        }

        /// <summary>A burner for a pot drawn at this order: its iron and the far flames behind the pot, the near ones before it.</summary>
        Burner MakeBurner(int order) => new Burner
        {
            body = Spr(_kit, "Kit/stove_burner", order - 2),
            back = Spr(_kit, null, order - 1),
            front = Spr(_kit, null, order + 2),
            phase = _panBurners.Count * .17f + order * .11f,
        };

        void TickStove(float dt)
        {
            if (_teaBurner == null || _def == null) return;
            Burn(_teaBurner, TeaX, HobFront, HobFrontK, _def.tea && KettleBoils, false, dt);
            foreach (var pair in _panBurners)
            {
                var c = pair.Key;
                Burn(pair.Value, c.potX, c.y, c.k, c.unlocked && OnTheFire(c.state, c.burnTime), c.state == CookState.Ready && c.t > c.burnTime - 4f, dt);
            }
        }

        /// <summary>A pan is on the fire while it cooks and for as long as what is in it can still burn.</summary>
        static bool OnTheFire(CookState state, float burnTime) => state == CookState.Cooking || (state == CookState.Ready && burnTime > 0f);

        /// <summary>One burner of the hob; it is there on every day, with or without its pan.</summary>
        void Burn(Burner b, float x, float middle, float k, bool lit, bool hot, float dt)
        {
            float want = lit ? 1f : 0f;
            b.grow = Application.isPlaying ? Mathf.MoveTowards(b.grow, want, dt * (want > 0f ? 5f : 9f)) : want;
            bool fire = b.grow > .02f;
            b.back.gameObject.SetActive(fire); b.front.gameObject.SetActive(fire);
            Stretch(b.body, x, middle, BurnerW * k, BurnerH * k);
            if (!fire) return;
            // it catches with a small leap, and stands taller when the food is about to burn
            float tall = b.grow + .35f * Mathf.Sin(b.grow * Mathf.PI) * (want > 0f ? 1f : 0f) + (hot ? .16f : 0f);
            int frame = Mathf.FloorToInt(Mathf.Repeat((Now + b.phase) * FlameRate, FlameFrames)) % FlameFrames;
            b.back.sprite = _flameBack[frame]; b.front.sprite = _flameFront[(frame + 2) % FlameFrames];
            float ring = middle + BurnerRing * k;
            foreach (var f in new[] { b.back, b.front }) Stretch(f, x, ring - BurnerRing * k * tall, BurnerW * k, BurnerH * k * tall);
        }
    }
}
