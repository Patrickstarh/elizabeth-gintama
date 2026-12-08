using System;

namespace ElizabethDesktopPet
{
    internal struct Pose
    {
        internal float Lift;
        internal float Tilt;
        internal float Squash;
        internal float Eyes;
        internal float Turn;
        internal float BodyTurn;
        internal float Feet;
        internal float Sway;
        internal float Pickup;
        internal int WalkDirection;
        internal float StepPhase;
        internal float Stride;
        internal bool Dancing;
        internal bool DanceAirborne;
        internal FootStep LeftStep;
        internal FootStep RightStep;
        internal bool Running;
        internal bool Umbrella;
        internal bool Settings;
        internal Headwear Headwear;
        internal float KatsuraYaw;
        internal float KatsuraTailLag;
        internal float HeadwearSwing;
        internal float HeadwearBounce;
        internal float Placard;
        internal bool PlacardLeft;
        internal int PlacardIndex;
        internal PlacardLanguage PlacardLanguage;
        internal string PlacardText;
        internal float Sleep;
        internal float SleepPhase;
        internal float UmbrellaShake;

        internal bool SameFrame(Pose other)
        {
            return Lift == other.Lift && Tilt == other.Tilt && Squash == other.Squash && Eyes == other.Eyes && Turn == other.Turn &&
                   BodyTurn == other.BodyTurn && Feet == other.Feet && Sway == other.Sway && Pickup == other.Pickup &&
                   WalkDirection == other.WalkDirection && StepPhase == other.StepPhase && Stride == other.Stride &&
                   Dancing == other.Dancing && DanceAirborne == other.DanceAirborne &&
                   LeftStep.SameAs(other.LeftStep) && RightStep.SameAs(other.RightStep) &&
                   Running == other.Running && Umbrella == other.Umbrella && Settings == other.Settings && Headwear == other.Headwear &&
                   KatsuraYaw == other.KatsuraYaw && KatsuraTailLag == other.KatsuraTailLag && HeadwearSwing == other.HeadwearSwing && HeadwearBounce == other.HeadwearBounce &&
                   Placard == other.Placard && PlacardLeft == other.PlacardLeft && PlacardIndex == other.PlacardIndex &&
                   PlacardLanguage == other.PlacardLanguage && PlacardText == other.PlacardText &&
                   Sleep == other.Sleep && SleepPhase == other.SleepPhase && UmbrellaShake == other.UmbrellaShake;
        }
    }

    internal struct FootStep
    {
        internal float Offset;
        internal float Lift;

        internal bool SameAs(FootStep other) { return Offset == other.Offset && Lift == other.Lift; }
    }

    internal sealed class PetAnimation
    {
        private const double BlinkPeriod = 6.1;
        private const double BlinkDuration = 0.11;
        // Poses are sampled between these beats. Times are seconds from the start of the action.
        private static readonly Keyframe[] Sign =
        {
            new Keyframe(0, 0, 0, 0, 0),
            new Keyframe(0.10, 0, 0, 0.012f, 0.30f),
            new Keyframe(0.25, 0, 0, 0, 1),
            new Keyframe(3.15, 0, 0, 0, 1),
            new Keyframe(3.42, 0, 0, 0, 0),
        };

        private static readonly Keyframe[] Hop =
        {
            new Keyframe(0, 0, 0, 0, 0),
            new Keyframe(0.13, 0, 0, 0.10f, 0),
            new Keyframe(0.25, 19, 1.5f, -0.04f, 0),
            new Keyframe(0.37, 26, 0, -0.04f, 0),
            new Keyframe(0.60, 0, 0, 0.10f, 0),
            new Keyframe(0.78, 0, 0, 0, 0),
        };

        private static readonly Keyframe[] Landing =
        {
            new Keyframe(0, 5, 0, 0, 0),
            new Keyframe(0.09, 0, 0, 0.09f, 0),
            new Keyframe(0.27, 0, 0, 0, 0),
        };

        private static readonly Keyframe[] Dance =
        {
            new Keyframe(0, 0, 0, 0, 0),
            new Keyframe(0.14, 0, -3, 0.05f, 0),
            new Keyframe(0.39, 0, 5, 0.02f, 0),
            new Keyframe(0.55, 0, 5, 0.035f, 0),
            new Keyframe(0.75, 0, 0, 0.04f, 0),
            new Keyframe(0.98, 0, -5, 0.02f, 0),
            new Keyframe(1.13, 0, -5, 0.035f, 0),
            new Keyframe(1.36, 0, 0, 0.08f, 0),
            new Keyframe(1.49, 11, 2, -0.025f, 0),
            new Keyframe(1.60, 8, -1.5f, -0.015f, 0),
            new Keyframe(1.71, 0, 0, 0.055f, 0),
            new Keyframe(1.88, 0, 0, 0, 0),
        };

        private static readonly Keyframe[] Shake =
        {
            new Keyframe(0, 0, 0, 0, 0),
            new Keyframe(0.23, 0, 2, 0, 0),
            new Keyframe(0.48, 0, -1.4f, 0, 0),
            new Keyframe(0.8, 0, 0, 0, 0),
        };

        private Keyframe[] action;
        private double started;
        private int placardIndex;
        private bool placardLeft;
        private PlacardLanguage placardLanguage;
        private string placardText;
        private float turnFrom;
        private float bodyTurnFrom;
        private int turnTarget;
        private double turnStarted;
        private float pickupFrom;
        private bool pickupTarget;
        private double pickupStarted;
        private Headwear movingHeadwear;
        private double headwearTime;
        private float headwearSwing;
        private float headwearBounce;
        private float katsuraYaw;
        private float tailLag;
        private double katsuraTurnTime;

        internal void PlaySign(double now, int index, bool left, PlacardLanguage language, string text = null)
        {
            placardIndex = index;
            placardLeft = left;
            placardLanguage = language;
            placardText = text;
            Play(Sign, now);
        }

        internal void PlayHop(double now) { Play(Hop, now); }
        internal void PlayLanding(double now) { Play(Landing, now); }
        internal void PlayDance(double now) { Play(Dance, now); }
        internal void PlayUmbrellaShake(double now) { Play(Shake, now); }
        internal static void Doze(ref Pose pose, double elapsed)
        {
            if (elapsed <= 0)
                return;

            float settled = Ease((float)Math.Min(1, elapsed / 0.65));
            pose.Sleep = settled;
            pose.SleepPhase = (float)((Math.Floor(elapsed * 12) / 12) % 2.5);
            pose.Eyes *= 1 - settled;
            pose.Tilt += 1.4f * settled;
            pose.Squash += settled * (0.033f + (float)Math.Round(0.013 * Math.Sin(elapsed * 2), 3));
        }
        internal void Cancel() { action = null; }

        internal void AnimateKatsuraTurn(ref Pose pose, double now, float destination)
        {
            const float halfTurn = (float)Math.PI;
            double elapsed = Math.Max(0, Math.Min(0.10, now - katsuraTurnTime));
            katsuraTurnTime = now;
            if (pose.Headwear != Headwear.Katsura)
            {
                katsuraYaw = 0;
                tailLag = 0;
                return;
            }

            float difference = destination - katsuraYaw;
            if (difference > halfTurn)
                difference -= 2 * halfTurn;
            else if (difference < -halfTurn)
                difference += 2 * halfTurn;

            float limit = 4.8f * (float)elapsed;
            float step = Math.Abs(difference) < 0.006f ? difference :
                difference * (float)(1 - Math.Exp(-9 * elapsed));
            step = Math.Max(-limit, Math.Min(limit, step));
            katsuraYaw += step;
            // Integrate the trailing angle from the signed turn, including at +/- pi.
            tailLag = Math.Max(-0.32f, Math.Min(0.32f,
                (tailLag - step) * (float)Math.Exp(-9 * elapsed)));
            if (Math.Abs(tailLag) < 0.001f && Math.Abs(difference) < 0.006f)
                tailLag = 0;

            if (katsuraYaw > halfTurn)
                katsuraYaw -= 2 * halfTurn;
            else if (katsuraYaw < -halfTurn)
                katsuraYaw += 2 * halfTurn;

            pose.KatsuraYaw = katsuraYaw;
            pose.KatsuraTailLag = tailLag;
            pose.Turn = (float)Math.Sin(katsuraYaw);
            pose.BodyTurn = 0.84f * pose.Turn;
        }

        internal void AnimateHeadwear(ref Pose pose, double now)
        {
            if (pose.Headwear != movingHeadwear)
            {
                movingHeadwear = pose.Headwear;
                headwearTime = now;
                headwearSwing = 0;
                headwearBounce = 0;
            }

            if (movingHeadwear == Headwear.None)
                return;

            double delta = Math.Max(0, Math.Min(0.1, now - headwearTime));
            headwearTime = now;
            double footfalls = 4 * Math.PI * pose.StepPhase;
            float pace = pose.Stride * (pose.Running ? 1.25f : 1);
            float swing = pace * pose.WalkDirection * (-0.27f + 0.76f * (float)Math.Sin(footfalls)) -
                          1.45f * (pose.Turn - pose.BodyTurn) - 0.55f * pose.Sway;
            float bounce = pace * 0.95f * (float)Math.Cos(footfalls);

            // The loose parts lag behind each step and ease back after the pet stops.
            float blend = (float)(1 - Math.Exp(-22 * delta));
            headwearSwing = Mix(headwearSwing, Math.Max(-1.2f, Math.Min(1.2f, swing)), blend);
            headwearBounce = Mix(headwearBounce, bounce, blend);
            if (Math.Abs(headwearSwing) < 0.012f && Math.Abs(swing) < 0.012f)
                headwearSwing = 0;
            if (Math.Abs(headwearBounce) < 0.012f && Math.Abs(bounce) < 0.012f)
                headwearBounce = 0;
            pose.HeadwearSwing = headwearSwing;
            pose.HeadwearBounce = headwearBounce;
        }

        internal bool IsPlaying(double now)
        {
            return action != null && now - started < action[action.Length - 1].Time;
        }

        internal static bool BlinkWithin(double now, double lead)
        {
            double phase = BlinkPhase(now);
            return phase < BlinkDuration || BlinkPeriod - phase <= lead;
        }

        private static double BlinkPhase(double now) { return (now + 1) % BlinkPeriod; }

        private void Play(Keyframe[] frames, double now)
        {
            action = frames;
            started = now;
        }

        internal Pose Sample(double now, bool dragging, int walkDirection, float stepPhase, bool sprinting = false,
                             float stride = 1)
        {
            bool playing = IsPlaying(now);
            double blink = BlinkPhase(now);
            var pose = new Pose
            {
                Eyes = blink < BlinkDuration ? (float)(1 - 0.93 * Math.Sin(blink / BlinkDuration * Math.PI)) : 1,
                Pickup = SamplePickup(now, dragging),
            };
            SampleTurn(ref pose, now, dragging || playing ? 0 : walkDirection);

            if (dragging)
            {
                float swing = (float)Math.Sin((now - pickupStarted) * 11);
                pose.Lift = 18 * pose.Pickup;
                pose.Squash = -0.04f * pose.Pickup;
                pose.Tilt = pose.Pickup * (-1.2f + 2.6f * swing);
                pose.Sway = pose.Pickup * 0.17f * swing;
                pose.Feet = pose.Pickup * 3.6f * swing;
                return pose;
            }

            if (!playing)
            {
                Cancel();
                pose.WalkDirection = stride > 0 ? walkDirection : 0;
                pose.StepPhase = stepPhase;
                pose.Stride = pose.WalkDirection == 0 ? 0 : stride;
                pose.Sway = 0.45f * (pose.Turn - pose.BodyTurn);
                pose.Tilt = (sprinting ? 5f : 2.5f) * pose.BodyTurn + 1.6f * pose.Sway;
                if (pose.WalkDirection != 0)
                {
                    pose.Running = sprinting;
                    pose.Lift = stride * (sprinting ? 5f : 2f) * (float)Math.Abs(Math.Sin(stepPhase * 2 * Math.PI));
                }
                return pose;
            }

            double elapsed = now - started;
            if (action == Shake)
                pose.UmbrellaShake = (float)Math.Max(0.001, elapsed / 0.8);
            if (action == Dance)
            {
                pose.Dancing = true;
                pose.DanceAirborne = elapsed >= 1.36 && elapsed < 1.71;
                pose.RightStep = SideStep(elapsed, 0.12, 0.39, 0.54, 0.74, 1);
                pose.LeftStep = SideStep(elapsed, 0.76, 0.99, 1.13, 1.36, -1);
                pose.Sway = (pose.RightStep.Offset + pose.LeftStep.Offset) / 27f;
            }

            for (int index = 1; index < action.Length; index++)
            {
                Keyframe next = action[index];
                if (elapsed > next.Time)
                    continue;

                Keyframe previous = action[index - 1];
                float t = (float)((elapsed - previous.Time) / (next.Time - previous.Time));
                float eased = Ease(t);
                pose.Lift = Mix(previous.Lift, next.Lift, eased);
                pose.Tilt = Mix(previous.Tilt, next.Tilt, eased);
                pose.Squash = Mix(previous.Squash, next.Squash, eased);
                if (action == Landing)
                {
                    pose.Lift = Mix(pose.Lift, 18, pose.Pickup);
                    pose.Squash -= 0.04f * pose.Pickup;
                }
                pose.Placard = Mix(previous.Placard, next.Placard, eased);
                pose.PlacardLeft = placardLeft;
                pose.PlacardIndex = placardIndex;
                pose.PlacardLanguage = placardLanguage;
                pose.PlacardText = action == Sign ? placardText : null;
                return pose;
            }

            return pose;
        }

        private float SamplePickup(double now, bool dragging)
        {
            float amount = Mix(pickupFrom, pickupTarget ? 1 : 0,
                               Ease((float)((now - pickupStarted) / (pickupTarget ? 0.18 : 0.16))));
            if (pickupTarget != dragging)
            {
                pickupFrom = amount;
                pickupTarget = dragging;
                pickupStarted = now;
            }

            return amount;
        }

        private static FootStep SideStep(double elapsed, double start, double plant, double leave, double end, int side)
        {
            if (elapsed < start || elapsed >= end)
                return new FootStep();

            const float reach = 22;
            if (elapsed >= plant && elapsed <= leave)
                return new FootStep { Offset = side * reach };

            bool outward = elapsed < plant;
            double fraction = outward ? (elapsed - start) / (plant - start) : (elapsed - leave) / (end - leave);
            float eased = Ease((float)fraction);
            return new FootStep
            {
                Offset = side * reach * (outward ? eased : 1 - eased),
                Lift = 9 * (float)Math.Sin(Math.PI * fraction),
            };
        }

        private void SampleTurn(ref Pose pose, double now, int direction)
        {
            double elapsed = now - turnStarted;
            pose.Turn = Mix(turnFrom, turnTarget, Ease((float)(elapsed / 0.20)));
            pose.BodyTurn = Mix(bodyTurnFrom, turnTarget, Ease((float)((elapsed - 0.06) / 0.28)));
            if (direction != turnTarget)
            {
                turnFrom = pose.Turn;
                bodyTurnFrom = pose.BodyTurn;
                turnTarget = direction;
                turnStarted = now;
            }
        }

        private static float Ease(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        private static float Mix(float from, float to, float amount)
        {
            return from + (to - from) * amount;
        }

        private struct Keyframe
        {
            internal readonly double Time;
            internal readonly float Lift;
            internal readonly float Tilt;
            internal readonly float Squash;
            internal readonly float Placard;

            internal Keyframe(double time, float lift, float tilt, float squash, float placard)
            {
                Time = time;
                Lift = lift;
                Tilt = tilt;
                Squash = squash;
                Placard = placard;
            }
        }
    }
}
