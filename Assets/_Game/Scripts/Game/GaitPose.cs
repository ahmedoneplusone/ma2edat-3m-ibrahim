using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// Where every part of a customer is at one moment. Pure arithmetic, so it runs every frame at whatever rate the
    /// phone draws, and the same numbers can be drawn and looked at outside Unity.
    ///
    /// Units are the figure's own box, 110 by 112 with y down, except the angles: degrees, turning left positive.
    /// </summary>
    public struct GaitPose
    {
        public struct Input
        {
            public int id;
            public float clock;       // runs while the customer is on screen
            public float yaw;         // 0 faces us, 1 walks to the side
            public float step;        // full strides walked
            public float effort;      // 0 standing, 1 walking
            public float speech;      // seconds into a sentence, below 0 when quiet
            public float cheer;       // seconds since the order was complete, below 0 otherwise
            public float anger;       // seconds since giving up, below 0 otherwise
            public float nerves;      // 0 calm, 1 about to leave
            public float greet;       // seconds since reaching the counter
        }

        public const float CheerTime = 1.15f, AngerTime = .8f;

        public int view;              // 0 front, 1 half turned, 2 side
        public int face;              // 0 calm, 1 happy, 2 angry
        public float hipX, hipY, hipTurn, wide, tall;
        public float headX, headY, headTurn;
        public float backArm, frontArm, armDrop;
        public float lids, mouth;     // 0..1

        /// <summary>1 while the eyes are shut; everybody blinks at their own times.</summary>
        static float BlinkAt(int id, float t)
        {
            float phase = Mathf.Repeat(t + id * 1.637f, 3.3f + (id & 3) * .41f);
            return phase > .34f && phase < .52f ? 1f : 0f;
        }

        static float Ramp(float a, float b, float t) { float f = Mathf.Clamp01((t - a) / (b - a)); return f * f * (3f - 2f * f); }

        public static GaitPose At(Input i)
        {
            var p = new GaitPose { wide = 1f, tall = 1f };
            float yaw = Mathf.Clamp01(i.yaw), still = 1f - i.effort;
            p.view = yaw > .77f ? 2 : yaw > .27f ? 1 : 0;
            // the body narrows into the turn, so the change of picture falls inside a movement instead of on its own
            p.wide = p.view == 0 ? 1f - .5f * yaw : p.view == 1 ? 1f - .28f * Mathf.Abs(yaw - .52f) : 1f - .25f * (1f - yaw);

            // the walk: two bounces to a stride, the body rolling over the standing leg and the head following late
            float turn = i.step * Mathf.PI * 2f, lift = Mathf.Abs(Mathf.Sin(turn));
            p.hipY -= 3.6f * lift * i.effort;
            p.hipTurn += 3.4f * Mathf.Sin(turn) * i.effort;
            p.tall += (.035f * lift - .02f) * i.effort;
            p.wide *= 1f - (.02f * lift - .012f) * i.effort;
            p.headTurn -= 4.2f * Mathf.Sin(turn - .7f) * i.effort;
            p.headY += 1.5f * Mathf.Cos(turn * 2f - .6f) * i.effort;
            float swing = 25f * Mathf.Sin(turn) * i.effort;
            p.backArm = swing; p.frontArm = -swing;

            // standing: breathing, a slow sway, and now and then a look along the counter
            float air = Mathf.Sin(i.clock * 2.4f + i.id);
            p.tall += .013f * air * still;
            p.headY -= .9f * Mathf.Sin(i.clock * 2.4f + i.id - .55f) * still;
            p.hipTurn += .9f * Mathf.Sin(i.clock * 1.1f + i.id * 2f) * still;
            float look = Mathf.Repeat(i.clock + i.id * 1.9f, 5.2f);
            float glance = (Ramp(2.1f, 2.35f, look) - Ramp(3.1f, 3.35f, look)) * ((i.id & 1) == 0 ? 1f : -1f);
            p.headX += 2.1f * glance * still;
            p.headTurn += (1.5f * Mathf.Sin(i.clock * 1.7f + i.id) - 5f * glance) * still;
            p.backArm += 2.2f * air * still; p.frontArm -= 2.2f * air * still;

            // reaching the counter: a small stop, forward and back
            if (i.greet >= 0f && i.greet < .45f)
            {
                float k = i.greet / .45f, spring = Mathf.Sin(k * Mathf.PI * 2.2f) * (1f - k);
                p.tall -= .075f * spring; p.wide *= 1f + .055f * spring;
                p.headY += 2.4f * spring;
            }

            if (i.nerves > 0f && i.cheer < 0f && i.anger < 0f)
            {
                p.headTurn += 2.6f * i.nerves * Mathf.Sin(i.clock * 27f);
                p.hipX += .8f * i.nerves * Mathf.Sin(i.clock * 31f);
                float tap = Mathf.Abs(Mathf.Sin(i.clock * 7f));
                p.hipY -= 1.2f * i.nerves * tap;
            }

            if (i.speech >= 0f && i.speech < 1.12f)
            {
                float open = Ramp(0f, .08f, i.speech) * (1f - Ramp(.96f, 1.12f, i.speech));
                p.mouth = Mathf.Abs(Mathf.Sin(i.speech * 14.1f)) * open;
                p.headY -= 1.3f * p.mouth;
                p.headTurn += 2f * Mathf.Sin(i.speech * 9f) * open;
            }

            if (i.cheer >= 0f && i.cheer < CheerTime)
            {
                // both arms up and two jumps, squashed on the way down
                float t = i.cheer, up = Ramp(0f, .13f, t) * (1f - Ramp(CheerTime - .2f, CheerTime, t));
                float hop = t < .92f ? Mathf.Abs(Mathf.Sin(t / .46f * Mathf.PI)) : 0f;
                p.hipY -= 11f * hop;
                float land = Mathf.Max(0f, 1f - hop * 4f) * up;
                p.tall += .07f * hop - .1f * land; p.wide *= 1f - .045f * hop + .08f * land;
                p.hipTurn += 4f * Mathf.Sin(t * 13f) * up;
                p.backArm = Mathf.Lerp(p.backArm, 152f + 14f * Mathf.Sin(t * 27f), up);
                p.frontArm = Mathf.Lerp(p.frontArm, -152f + 14f * Mathf.Sin(t * 27f), up);
                p.headTurn += 6f * Mathf.Sin(t * 13f - .5f) * up;
                p.face = 1; p.mouth = 0f;
            }
            else if (i.cheer >= CheerTime) p.face = 1;

            if (i.anger >= 0f)
            {
                float t = i.anger, up = Ramp(0f, .1f, t) * (1f - Ramp(AngerTime - .15f, AngerTime, t));
                p.headTurn += 8f * Mathf.Sin(t * 25f) * up;
                p.hipX += 1.4f * Mathf.Sin(t * 38f) * up;
                p.tall += .045f * up; p.headY -= 1.6f * up;
                p.backArm = Mathf.Lerp(p.backArm, 26f + 6f * Mathf.Sin(t * 30f), up);
                p.frontArm = Mathf.Lerp(p.frontArm, -26f - 6f * Mathf.Sin(t * 30f), up);
                p.face = 2; p.mouth = 0f;
                if (i.effort > 0f) { p.hipY -= 1.4f * lift * i.effort; p.hipTurn += 1.2f * i.effort; }
            }

            p.lids = p.view == 0 && p.face == 0 ? BlinkAt(i.id, i.clock) : 0f;
            if (p.view != 0) { p.mouth = 0f; }
            return p;
        }
    }
}
