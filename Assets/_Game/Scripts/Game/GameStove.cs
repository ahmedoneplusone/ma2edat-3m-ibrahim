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
        const float PipeY = 343f;            // the middle of the gas pipe and of every burner on it
        const float PanY = 353.5f;           // where the bottom of a pan ends on the grate, seen a little from above
        const float BurnerW = 90f, BurnerH = 64.8f, BurnerPipe = 0f, BurnerGrate = -10.5f, BurnerRing = 8f;   // in the burner's picture, from its middle
        const int FlameFrames = 6;
        const float FlameRate = 13f;

        sealed class Burner
        {
            public SpriteRenderer body, back, front;
            public float phase, grow;
        }

        Burner _foulBurner, _teaBurner, _reserveBurner;
        readonly Dictionary<Cooker, Burner> _panBurners = new Dictionary<Cooker, Burner>();
        readonly Sprite[] _flameBack = new Sprite[FlameFrames], _flameFront = new Sprite[FlameFrames];
        readonly SpriteRenderer[] _pipeClamps = new SpriteRenderer[4];

        /// <summary>The free place beside the fries is taken by the dish of the day or by a bigger cart's spare kettle.</summary>
        bool SpareUsed => _def != null && (_def.featured != null || (_expanded && _def.tea));

        void BuildStove()
        {
            for (int i = 0; i < FlameFrames; i++) { _flameBack[i] = Art("Kit/stove_back_" + i); _flameFront[i] = Art("Kit/stove_front_" + i); }
            Stretch(Spr(_kit, "Kit/stove_pipe", OStation - 4), FoulCx + 440f, PipeY, 880f, 9f);      // from the ful pot's burner, out of the picture at the right
            for (int i = 0; i < _pipeClamps.Length; i++) _pipeClamps[i] = Spr(_kit, "Kit/stove_clamp", OStation - 3);
            _foulBurner = MakeBurner(OStation);
            _teaBurner = MakeBurner(OStation + Front + 1);
            _reserveBurner = MakeBurner(OStationTop + 1);
            foreach (var c in new[] { _boil, _fries, _taameya }) _panBurners[c] = MakeBurner(OStation + Front);
        }

        /// <summary>A burner for a pot drawn at this order: its iron and the far flames behind the pot, the near ones before it.</summary>
        Burner MakeBurner(int order) => new Burner
        {
            body = Spr(_kit, "Kit/stove_burner", order - 2),
            back = Spr(_kit, null, order - 1),
            front = Spr(_kit, null, order + 2),
            phase = _panBurners.Count * .17f + order * .11f,
        };

        void LayClamps()
        {
            float pan = _fries.potX;
            float[] at = { 21f, (BreadX + 52f + pan - 42f) / 2f, (pan + EggX) / 2f, 829f };
            for (int i = 0; i < _pipeClamps.Length; i++)
            {
                Center(_pipeClamps[i], at[i], PipeY, 12.5f);
                _pipeClamps[i].enabled = i != 0 && (i != 2 || !SpareUsed);
            }
        }

        void TickStove(float dt)
        {
            if (_foulBurner == null || _def == null) return;
            Burn(_foulBurner, true, FoulCx, 1f, _refill > 0f, false, dt);
            Burn(_teaBurner, _def.tea, TeaX, 1f, _heat > 0f, false, dt);
            Burn(_reserveBurner, _expanded && _def.tea, _reserveX, _reserveK, _reserve != null && _reserve.Remaining > 0f, false, dt);
            foreach (var pair in _panBurners)
            {
                var c = pair.Key;
                Burn(pair.Value, c.unlocked, c.potX, 1f, OnTheFire(c.state, c.burnTime), c.state == CookState.Ready && c.t > c.burnTime - 4f, dt);
            }
        }

        /// <summary>A pan is on the fire while it cooks and for as long as what is in it can still burn.</summary>
        static bool OnTheFire(CookState state, float burnTime) => state == CookState.Cooking || (state == CookState.Ready && burnTime > 0f);

        void Burn(Burner b, bool there, float x, float k, bool lit, bool hot, float dt)
        {
            b.body.gameObject.SetActive(there);
            float want = there && lit ? 1f : 0f;
            b.grow = Application.isPlaying ? Mathf.MoveTowards(b.grow, want, dt * (want > 0f ? 5f : 9f)) : want;
            bool fire = there && b.grow > .02f;
            b.back.gameObject.SetActive(fire); b.front.gameObject.SetActive(fire);
            if (!there) return;
            float middle = PipeY - BurnerPipe * k;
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
