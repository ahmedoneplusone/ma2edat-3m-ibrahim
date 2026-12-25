using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// A customer built from separate pictures (torso, arms, head, lids, mouth) that are moved every frame.
    ///
    /// The figure used to be composed whole by the processor, 20 times a second for walking and shared between everybody
    /// on screen, so people jerked along while the rest of the game ran at the phone's own rate. The parts are drawn
    /// ahead of time now (Tools/guests/build.py) and only their positions change, which costs almost nothing and is as
    /// smooth as the screen.
    /// </summary>
    public sealed class GaitRig
    {
        const float U = 0.01f;                    // world units per design unit, as in Game
        const float FeetX = 55f, FeetY = 112f;    // the point of the figure's box that stands on the counter line
        const int BackArm = 0, Torso = 1, FrontArm = 2, Head = 3, Joy = 4, Anger = 5, Lids = 6, Mouth = 7;
        public const int People = 14;
        static readonly Dictionary<int, Sprite> Cut = new Dictionary<int, Sprite>();

        static int Key(int id, int part, int view) => id * 24 + view * 8 + part;

        /// <param name="bust">Cut level with the counter line, for a portrait with nothing in front of it.</param>
        static Sprite Get(int id, int part, int view, bool bust = false)
        {
            int key = Key(id, part, view), saved = bust ? key + 100000 : key;
            if (Cut.TryGetValue(saved, out var have) && have != null) return have;
            var sheet = Game.Load("Guest/g" + id);
            if (sheet == null || !GuestParts.All.TryGetValue(key, out var p)) return null;
            float above = (1f - p.pivotY) * p.h, tall = p.h;       // pixels from the part's top to its joint, and to its cut
            if (bust) tall = Mathf.Clamp((FeetY - p.boxY) * GuestParts.PixelsPerUnit + above, 4f, p.h);
            var sprite = Sprite.Create(sheet.texture, new Rect(p.x, p.y + p.h - tall, p.w, tall), new Vector2(p.pivotX, 1f - above / tall),
                GuestParts.PixelsPerUnit / U, 0, SpriteMeshType.FullRect);
            sprite.name = "guest " + id + "." + view + "." + part;
            Cut[saved] = sprite;
            return sprite;
        }

        readonly int _id;
        readonly bool _bust;
        readonly Transform _hip, _neck;
        readonly SpriteRenderer _back, _torso, _front, _head, _lids, _mouth;
        readonly SpriteRenderer[] _all;
        int _order = int.MinValue;
        int _view = -1, _face = -1;
        Color _tint = Color.white;

        public GaitRig(Transform root, int id, int order, bool bust = false)
        {
            _bust = bust; _id = Mathf.Clamp(id, 0, People - 1);
            _hip = Node(root, "hip");
            _back = Add(_hip, "back arm", 0); _torso = Add(_hip, "torso", 1); _front = Add(_hip, "front arm", 2);
            _neck = Node(_hip, "neck");
            _head = Add(_neck, "head", 3); _lids = Add(_neck, "lids", 4); _mouth = Add(_neck, "mouth", 4);
            _all = new[] { _back, _torso, _front, _head, _lids, _mouth };
            Order = order;
        }

        static Transform Node(Transform parent, string name)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); return t;
        }

        /// <summary>
        /// All the parts share one sorting order and are told apart by their depth, a thousandth of a unit each, so a whole
        /// person can be put behind or in front of something with one number. The caller gives each person a depth of
        /// their own (Between apart), or two people passing would mix their arms.
        /// </summary>
        public const float Between = .01f;
        static SpriteRenderer Add(Transform parent, string name, int layer)
        {
            var sr = Node(parent, name).gameObject.AddComponent<SpriteRenderer>();
            sr.transform.localPosition = new Vector3(0f, 0f, -.001f * layer); return sr;
        }
        static Vector3 Flat(Vector3 at, Transform keep) => new Vector3(at.x, at.y, keep.localPosition.z);

        /// <summary>A part's joint, from the point the figure stands on.</summary>
        Vector3 At(int part, int view)
        {
            var p = GuestParts.All[Key(_id, part, view)];
            return new Vector3((p.boxX - FeetX) * U, (FeetY - p.boxY) * U, 0f);
        }

        public int Order { set { if (value == _order || _hip == null) return; _order = value; foreach (var part in _all) part.sortingOrder = value; } }

        public void Show(in GaitPose p) => Show(p, Color.white);

        public void Show(in GaitPose p, Color tint)
        {
            if (_hip == null) return;
            int view = Mathf.Clamp(p.view, 0, 2);
            if (view != _view || p.face != _face)
            {
                _view = view; _face = p.face;
                _back.sprite = Get(_id, BackArm, view, _bust); _torso.sprite = Get(_id, Torso, view, _bust); _front.sprite = Get(_id, FrontArm, view, _bust);
                _head.sprite = Get(_id, view != 0 || _face == 0 ? Head : _face == 1 ? Joy : Anger, view);
                if (_lids.sprite == null) { _lids.sprite = Get(_id, Lids, 0); _mouth.sprite = Get(_id, Mouth, 0); }
                _back.transform.localPosition = Flat(At(BackArm, view), _back.transform);
                _torso.transform.localPosition = Flat(At(Torso, view), _torso.transform);
                _front.transform.localPosition = Flat(At(FrontArm, view), _front.transform);
                _mouth.transform.localPosition = Flat(At(Mouth, 0) - At(Head, 0), _mouth.transform);
            }
            _hip.localPosition = new Vector3(p.hipX * U, -p.hipY * U, 0f);
            _hip.localRotation = Quaternion.Euler(0f, 0f, p.hipTurn);
            _hip.localScale = new Vector3(p.wide, p.tall, 1f);
            _back.transform.localRotation = Quaternion.Euler(0f, 0f, p.backArm);
            _front.transform.localRotation = Quaternion.Euler(0f, 0f, p.frontArm);
            _neck.localPosition = At(Head, view) + new Vector3(p.headX * U, -p.headY * U, 0f);
            _neck.localRotation = Quaternion.Euler(0f, 0f, p.headTurn);
            _lids.enabled = p.lids > .5f;
            _mouth.enabled = p.mouth > .05f;
            if (_mouth.enabled) _mouth.transform.localScale = new Vector3(1f - .16f * p.mouth, p.mouth, 1f);
            if (tint == _tint) return;
            _tint = tint;
            _back.color = _torso.color = _front.color = _head.color = _lids.color = _mouth.color = tint;
        }
    }
}
