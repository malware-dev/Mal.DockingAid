using System;
using System.Collections.Generic;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace Mal.DockingAid
{
    /// <summary>Draws the docking LCD's sprites from a <see cref="DockingScreenView" />, with no call into the game.</summary>
    public class DockingScreen
    {
        /// <summary>The font every text on the screen is drawn in.</summary>
        /// <remarks>The game's default font: smaller glyphs than Monospace leave more room for sprites on small LCDs.</remarks>
        public const string FontId = "White";

        // Sprite rotation helpers (radians, CW because screen Y grows down).
        const float HalfPi = (float)(Math.PI / 2.0);
        const float Pi = (float)Math.PI;

        // All sprite pixel sizes AND text scales derive from reticleRadius via
        // ratios in BuildLayout, so the whole indicator scales with the
        // surface. SE's text scale is in pixels, NOT visual size: fixed text
        // scales would render fixed-pixel text that takes proportionally too
        // much of a small LCD or too little of a large one. Layout calibrated
        // for the smallest realistic case: a 256 × 256 small text panel
        // (radius ~90 with the 0.35 multiplier below).
        const float ReticleMultiplier = 0.35f;
        const float ReferenceRadius = 90f;

        // SE's "White" font is ~28 px tall at scale 1.0. Line-height /
        // text-centring offsets scale with the text scale, NOT with
        // reticleRadius: the actual text height grows with the scale.
        const float FontHeightPx = 28f;
        const float FontHalfHeightPx = 14f;

        readonly Func<string, float, float> _measureWidth;

        DockingAidPalette _palette = DockingAidPalette.Default;

        /// <summary>
        ///     Creates a screen that measures text with <paramref name="measureWidth" />: the width in pixels of a
        ///     text drawn in <see cref="FontId" /> at a scale.
        /// </summary>
        public DockingScreen(Func<string, float, float> measureWidth)
        {
            _measureWidth = measureWidth;
        }

        // Surface-derived sizes for one frame. Everything that was a magic
        // pixel constant is a ratio of ReticleRadius here.
        struct Layout
        {
            public Vector2 ViewportTopLeft;
            public Vector2 SurfaceSize;
            public Vector2 Center;
            public float ReticleRadius;
            public float BoreSize;
            public float ThrustMarkSize;
            public float TipGap;
            public float RailThickness;
            public float NumericTextScale;
            public float AlertTextScale;
            public float SubtextScale;
            public float BigTextScale;
            public float Margin;
            public float BigTextNudge;
            public float NumericTextHeight;
            public float RollVerticalNudge;
            public float RingStroke;
        }

        static Layout BuildLayout(Vector2 surfaceSize, Vector2 textureSize)
        {
            var viewportTopLeft = (textureSize - surfaceSize) * 0.5f;
            float reticleRadius = Math.Min(surfaceSize.X, surfaceSize.Y) * ReticleMultiplier;
            // Text-scale multiplier: 1.0 on a 256-LCD, 2.0 on a 512-LCD, etc.
            float textScale = reticleRadius / ReferenceRadius;

            float numericTextScale = 0.55f * textScale;
            // Alert text (NO TARGET, NO ANTENNA, ...) sits ALONE on the panel
            // as the only thing the pilot needs to read in a fault state,
            // sized large so it's instantly legible on the smallest corner LCDs.
            float alertTextScale = 1.9f * textScale;
            // Subtext (the why-no-target hint under "NO TARGET") at 2× the
            // numeric line scale: readable from a pilot seat without
            // competing with the alert above.
            float subtextScale = 1.1f * textScale;
            float bigTextScale = 1.7f * textScale;

            return new Layout
            {
                ViewportTopLeft = viewportTopLeft,
                SurfaceSize = surfaceSize,
                Center = viewportTopLeft + surfaceSize * 0.5f,
                ReticleRadius = reticleRadius,
                // Sprite pixel sizes: ratios calibrated so a 256-LCD looks
                // right; on a 512-LCD everything is naturally double.
                BoreSize = reticleRadius * 0.32f,
                TipGap = Math.Max(1f, reticleRadius * 0.015f),
                ThrustMarkSize = reticleRadius * 0.36f,
                RailThickness = Math.Max(1f, reticleRadius * 0.02f),
                Margin = Math.Max(2f, reticleRadius * 0.05f),
                // Text-related dimensions track the text scale × font glyph
                // metrics, NOT the reticle: line gap must match real text
                // height or numeric lines overlap.
                NumericTextScale = numericTextScale,
                AlertTextScale = alertTextScale,
                SubtextScale = subtextScale,
                BigTextScale = bigTextScale,
                BigTextNudge = bigTextScale * FontHalfHeightPx,
                NumericTextHeight = numericTextScale * FontHeightPx,
                // 4 virtual px at the 256-LCD baseline; scales with surface.
                RollVerticalNudge = 4f * textScale,
                // Ring stroke for the constructed-ring reticle and target ring.
                // 0.0625 matches the intrinsic stroke ratio of Circle_Hollow.dds
                // (16 px / 256 radius on the 512² atlas tile); 2 px floor keeps
                // it visible on the smallest text panels where R·K dips below
                // ~3 px and the hollow-circle texture's sampled stroke washes
                // out entirely.
                RingStroke = Math.Max(2f, reticleRadius * 0.0625f),
            };
        }

        /// <summary>
        ///     Adds the sprites for <paramref name="view" /> to <paramref name="sprites" />, for a surface of
        ///     <paramref name="surfaceSize" /> centred in a texture of <paramref name="textureSize" />, in the colours of
        ///     <paramref name="palette" />.
        /// </summary>
        public void Draw(DockingScreenView view, Vector2 surfaceSize, Vector2 textureSize, DockingAidPalette palette,
            List<MySprite> sprites)
        {
            _palette = palette;
            var layout = BuildLayout(surfaceSize, textureSize);

            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "SquareSimple",
                Position = layout.Center,
                Size = layout.SurfaceSize,
                Color = _palette.Background,
                Alignment = TextAlignment.CENTER
            });

            switch (view.Kind)
            {
                case DockingScreenKind.SessionNotReady:
                    DrawCenteredText(sprites, layout, "session not ready", _palette.Foreground, layout.AlertTextScale);
                    return;

                case DockingScreenKind.NoDockingConnector:
                    DrawCenteredText(sprites, layout, "NO DOCKING CONNECTOR", _palette.Foreground, layout.AlertTextScale);
                    return;

                case DockingScreenKind.NoAntenna:
                    DrawCenteredText(sprites, layout, "NO ANTENNA", _palette.Foreground, layout.AlertTextScale);
                    return;

                case DockingScreenKind.NoTarget:
                    float noTargetScale = DrawCenteredText(sprites, layout, "NO TARGET", _palette.Foreground, layout.AlertTextScale);
                    string hint = NoTargetHint(view.NoTargetReason);
                    if (hint != null)
                        DrawSubtext(sprites, layout, hint, _palette.Body, noTargetScale);
                    return;

                case DockingScreenKind.Locked:
                    DrawReticle(sprites, layout, _palette.Accent);
                    DrawCenteredBigText(sprites, layout, "LOCKED", _palette.Accent);
                    DrawConnectorLabel(sprites, layout, view.ConnectorName, _palette.Foreground);
                    return;

                case DockingScreenKind.NoPilotReference:
                    DrawNoPilotReference(sprites, layout, view);
                    return;

                default:
                    DrawTracking(sprites, layout, view);
                    return;
            }
        }

        // Brightness follows attention: anything the pilot actively flies
        // toward gets the bright status colour; pure static reference recedes
        // to dim Chrome. So the projected TARGET ring, the pitch/yaw cross, and
        // the live roll chevrons are bright; only the fixed reticle and the
        // static reference chevrons + rails are Chrome.
        // Order matters: the reticle and target ring are both constructed from
        // a filled disc plus a background-colour inner disc, so anything
        // visible inside them draws AFTER them. Cross + chevrons over both rings.
        // The thrust mark sits in a cutout in the reticle's lower half that is there
        // with or without one, over the rail and the target ring; the pitch, yaw and
        // roll cues draw over both, so no cue is lost in it.
        void DrawTracking(List<MySprite> sprites, Layout layout, DockingScreenView view)
        {
            var alignment = view.Alignment;
            var indicatorColor = view.IsReady ? _palette.Accent : DockingAlignment.ColorFor(alignment, _palette);

            DrawReticle(sprites, layout, _palette.Body);
            DrawTargetRing(sprites, layout, view.Ring, indicatorColor);
            DrawRails(sprites, layout, _palette.Body);
            var cutout = layout.ThrustMarkSize * 1.2f;
            AddSprite(sprites, "Circle", ThrustMarkCentre(layout), new Vector2(cutout, cutout), _palette.Background, 0f);
            if (!view.IsReady)
                DrawThrustMark(sprites, layout, alignment);
            DrawPitchYawNotches(sprites, layout, alignment, indicatorColor);
            DrawRollChevronPair(sprites, layout, 0.0, _palette.Chrome);
            DrawRollChevronPair(sprites, layout, alignment.InputRoll, indicatorColor);
            DrawNumerics(sprites, layout, alignment.Range, view.Closure, _palette.Foreground);
            DrawConnectorLabel(sprites, layout, view.ConnectorName, _palette.Foreground);
            if (view.IsReady)
                DrawCenteredBigText(sprites, layout, "READY", _palette.Accent);
        }

        // Where the thrust mark sits: midway between the centre chevrons and the rim, on the vertical rail.
        static Vector2 ThrustMarkCentre(Layout layout) => layout.Center + new Vector2(0f, layout.ReticleRadius * 0.6f);

        // The ship directions to thrust.
        const int Right = 0, Left = 1, Up = 2, Down = 3, Forward = 4, Back = 5;

        // The largest lateral error as one symbol in the reticle's lower half, in the ship's own terms: the
        // translation keys are in the ship's frame whichever way the connector and the screen face. An arrow for right,
        // left, up and down; a double chevron, up for forward and down for back. Nothing once the lateral error is
        // inside the good limit. In the text colour, apart from the
        // alignment colours the chevrons carry.
        void DrawThrustMark(List<MySprite> sprites, Layout layout, AlignmentData alignment)
        {
            if (alignment.LateralLength <= DockingAlignment.GoodLateral)
                return;
            var thrust = alignment.Thrust;
            var color = _palette.Foreground;
            var direction = -1;
            var largest = 0.0;
            Pick(thrust.X > 0 ? Right : Left, Math.Abs(thrust.X), ref direction, ref largest);
            Pick(thrust.Y > 0 ? Up : Down, Math.Abs(thrust.Y), ref direction, ref largest);
            Pick(thrust.Z > 0 ? Forward : Back, Math.Abs(thrust.Z), ref direction, ref largest);

            var at = ThrustMarkCentre(layout);
            var symbol = layout.ThrustMarkSize;
            // Shifted toward its tip so its centroid, not its box, sits on its place: it looks centred rather than measures
            // centred. 0.23 of the box is measured from the game's Triangle sprite (Lumel.Sim), whose triangle leaves room
            // at the tip: its centroid sits that far behind the box's middle.
            var arrow = symbol * 0.8f;
            var weight = arrow * 0.23f;
            switch (direction)
            {
                case Right: AddSprite(sprites, "Triangle", at + new Vector2(weight, 0f), new Vector2(arrow, arrow), color, HalfPi); return;
                case Left: AddSprite(sprites, "Triangle", at - new Vector2(weight, 0f), new Vector2(arrow, arrow), color, -HalfPi); return;
                case Up: AddSprite(sprites, "Triangle", at - new Vector2(0f, weight), new Vector2(arrow, arrow), color, 0f); return;
                case Down: AddSprite(sprites, "Triangle", at + new Vector2(0f, weight), new Vector2(arrow, arrow), color, Pi); return;
            }

            // Two chevrons lying one behind the other on a floor that runs away up the screen, seen in perspective: forward
            // points them away, back is the same pair turned round where it lies.
            var away = direction == Forward;
            var middle = FloorHeight / ((NearChevronDepth + FarChevronDepth) * 0.5f);
            DrawFloorChevron(sprites, at, layout.ThrustMarkSize, NearChevronDepth, middle, away, color);
            DrawFloorChevron(sprites, at, layout.ThrustMarkSize, FarChevronDepth, middle, away, color);
        }

        // The floor the forward and back chevrons lie on, in units of the thrust mark: a point at depth z draws FloorHeight / z
        // below the horizon, and the chevron's arms reach FloorSpread / z either side.
        const float FloorHeight = 2.9f;
        const float FloorSpread = 0.85f;
        const float NearChevronDepth = 2.5f;
        const float FarChevronDepth = 3.2f;
        const float ChevronLength = 0.5f;

        // One chevron on the floor at a depth, pointing away or toward the pilot, drawn with the chevron sprite stretched to
        // its tip and arm ends there. In ArrowSingle.dds (the AH_BoreSight sprite, measured) the chevron runs 0.235 of the
        // sprite's length from its tip to its arm ends, its tip 0.141 ahead of the middle, and spans half its height across.
        static void DrawFloorChevron(List<MySprite> sprites, Vector2 at, float unit, float depth, float middle, bool away, Color color)
        {
            var tipDepth = away ? depth + ChevronLength * 0.5f : depth - ChevronLength * 0.5f;
            var endDepth = away ? depth - ChevronLength * 0.5f : depth + ChevronLength * 0.5f;
            var tipY = FloorHeight / tipDepth;
            var endY = FloorHeight / endDepth;
            var length = Math.Abs(tipY - endY) / 0.235f;
            var across = FloorSpread / endDepth / 0.25f;
            var centreY = tipY + (away ? 0.141f : -0.141f) * length;
            AddSprite(sprites, "AH_BoreSight", at + new Vector2(0f, (centreY - middle) * unit), new Vector2(length, across) * unit,
                color, away ? -HalfPi : HalfPi);
        }

        static void AddSprite(List<MySprite> sprites, string data, Vector2 at, Vector2 size, Color color, float rotation)
        {
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = data,
                Position = at,
                Size = size,
                Color = color,
                RotationOrScale = rotation,
                Alignment = TextAlignment.CENTER
            });
        }

        // Keeps the direction with the largest error.
        static void Pick(int candidate, double size, ref int direction, ref double largest)
        {
            if (size <= largest)
                return;
            direction = candidate;
            largest = size;
        }

        // Centred text with a background-coloured outline, so it reads over the rails, the rim and the ring: the text
        // drawn eight times around its place in the background colour, then once on top.
        void DrawOutlinedText(List<MySprite> sprites, Vector2 position, string text, Color color, float scale)
        {
            var width = Math.Max(1f, scale * 2f);
            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    if (x != 0 || y != 0)
                        DrawText(sprites, position + new Vector2(x, y) * width, text, _palette.Background, scale, TextAlignment.CENTER);
                }
            }

            DrawText(sprites, position, text, color, scale, TextAlignment.CENTER);
        }

        // Nobody on this client is piloting the source construct, so "up" is
        // undefined: show the still-valid range/closure/target instead of a
        // ring drawn in a meaningless orientation.
        void DrawNoPilotReference(List<MySprite> sprites, Layout layout, DockingScreenView view)
        {
            DrawReticle(sprites, layout, _palette.Chrome);
            DrawNumerics(sprites, layout, view.Range, view.Closure, _palette.Body);
            DrawCenteredText(sprites, layout, "NO PILOT REFERENCE", _palette.Foreground, layout.AlertTextScale);
            DrawConnectorLabel(sprites, layout, view.ConnectorName, _palette.Foreground);
        }

        // Constructed ring: filled Circle in ring colour with a slightly
        // smaller filled Circle in background colour stacked on top. Gives a
        // controllable stroke that stays crisp at every panel size, where the
        // hollow-circle texture's sampled stroke goes sub-pixel on small LCDs.
        void DrawReticle(List<MySprite> sprites, Layout layout, Color color)
        {
            float outerD = layout.ReticleRadius * 2f;
            float innerD = Math.Max(0f, outerD - layout.RingStroke * 2f);
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "Circle",
                Position = layout.Center,
                Size = new Vector2(outerD, outerD),
                Color = color,
                Alignment = TextAlignment.CENTER
            });
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "Circle",
                Position = layout.Center,
                Size = new Vector2(innerD, innerD),
                Color = _palette.Background,
                Alignment = TextAlignment.CENTER
            });
        }

        void DrawCenteredBigText(List<MySprite> sprites, Layout layout, string text, Color color)
        {
            // Text origin sits roughly on the baseline; nudged up so it
            // visually centres on the reticle middle.
            DrawOutlinedText(sprites, layout.Center - new Vector2(0f, layout.BigTextNudge), text, color, layout.BigTextScale);
        }

        // Single line at the bottom-centre of the surface: which of the
        // ship's docking connectors is driving the indicator.
        static void DrawConnectorLabel(List<MySprite> sprites, Layout layout, string name, Color color)
        {
            var pos = layout.ViewportTopLeft + new Vector2(
                layout.SurfaceSize.X * 0.5f,
                layout.SurfaceSize.Y - layout.Margin - layout.NumericTextHeight);
            DrawText(sprites, pos, name ?? "(unnamed)", color, layout.NumericTextScale, TextAlignment.CENTER);
        }

        static void DrawRails(List<MySprite> sprites, Layout layout, Color railColor)
        {
            float diameter = layout.ReticleRadius * 2f;

            // Vertical pitch rail through centre
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "SquareSimple",
                Position = layout.Center,
                Size = new Vector2(layout.RailThickness, diameter),
                Color = railColor,
                Alignment = TextAlignment.CENTER
            });
            // Horizontal yaw rail through centre
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "SquareSimple",
                Position = layout.Center,
                Size = new Vector2(diameter, layout.RailThickness),
                Color = railColor,
                Alignment = TextAlignment.CENTER
            });
        }

        static void DrawPitchYawNotches(List<MySprite> sprites, Layout layout, AlignmentData a, Color indicatorColor)
        {
            // Pitch notch: pair of AH_BoreSight chevrons flanking the vertical
            // rail (> <), tips pointing at the rail at the pitch position.
            // Positive InputPitch = pilot needs to push pitch UP to null the
            // error ⇒ notch above centre (stick-direction convention).
            float notchY = layout.Center.Y - (float)(a.InputPitch * layout.ReticleRadius);
            notchY = MathHelper.Clamp(notchY,
                layout.Center.Y - layout.ReticleRadius,
                layout.Center.Y + layout.ReticleRadius);
            float boreOff = layout.BoreSize * 0.5f + layout.TipGap;
            // Left chevron: default ">" points right at the rail
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = new Vector2(layout.Center.X - boreOff, notchY),
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = indicatorColor,
                Alignment = TextAlignment.CENTER
            });
            // Right chevron: rotated 180° → "<" points left at the rail
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = new Vector2(layout.Center.X + boreOff, notchY),
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = indicatorColor,
                RotationOrScale = Pi,
                Alignment = TextAlignment.CENTER
            });

            // Yaw notch: pair of AH_BoreSight chevrons flanking the horizontal
            // rail (v above, ^ below), tips pointing at the rail at the yaw
            // position. Positive InputYaw = pilot needs to push yaw RIGHT ⇒
            // notch right of centre.
            float notchX = layout.Center.X + (float)a.InputYaw * layout.ReticleRadius;
            notchX = MathHelper.Clamp(notchX,
                layout.Center.X - layout.ReticleRadius,
                layout.Center.X + layout.ReticleRadius);
            // Top chevron: rotated 90° CW → "v" points down at the rail
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = new Vector2(notchX, layout.Center.Y - boreOff),
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = indicatorColor,
                RotationOrScale = HalfPi,
                Alignment = TextAlignment.CENTER
            });
            // Bottom chevron: rotated 270° CW (-90°) → "^" points up at the rail
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = new Vector2(notchX, layout.Center.Y + boreOff),
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = indicatorColor,
                RotationOrScale = -HalfPi,
                Alignment = TextAlignment.CENTER
            });
        }

        // The target connector's mating ring, scaled into an ellipse (and
        // rotated) to mimic perspective; see DockingProjection for the math.
        // Same construction as the reticle, so the two rings read as visually
        // related: concentric and equal-sized means aligned.
        void DrawTargetRing(List<MySprite> sprites, Layout layout, RingGeometry geometry, Color color)
        {
            var ring = DockingProjection.Project(geometry, layout.Center, layout.ReticleRadius, layout.SurfaceSize.Length());

            // A ring outside the viewport, including the behind-camera fallback
            // DockingProjection encodes as a far off-viewport ScreenCenter,
            // shows as an edge-of-screen arrow pointing at it.
            if (IsOutsideViewport(layout, ring.ScreenCenter))
            {
                DrawOffScreenArrow(sprites, layout, ring.ScreenCenter, color);
                return;
            }

            // Subtracting 2·RingStroke from each axis keeps the stroke
            // perceptually constant along the rim's perpendicular, even though
            // the ellipse is highly eccentric at edge-on tilt.
            float innerMajor = Math.Max(0f, ring.MajorDiameterPx - layout.RingStroke * 2f);
            float innerMinor = Math.Max(0f, ring.MinorDiameterPx - layout.RingStroke * 2f);
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "Circle",
                Position = ring.ScreenCenter,
                Size = new Vector2(ring.MajorDiameterPx, ring.MinorDiameterPx),
                Color = color,
                RotationOrScale = ring.RotationRadians,
                Alignment = TextAlignment.CENTER
            });
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "Circle",
                Position = ring.ScreenCenter,
                Size = new Vector2(innerMajor, innerMinor),
                Color = _palette.Background,
                RotationOrScale = ring.RotationRadians,
                Alignment = TextAlignment.CENTER
            });
        }

        // Inset around the viewport edge that the off-screen arrow lives in;
        // also the "is the ring outside the visible area" test. The boresight
        // half-size plus a margin keeps the arrow fully inside the screen with
        // its tip pointing at the rim.
        static float OffScreenInset(Layout layout)
        {
            return layout.BoreSize * 0.75f + layout.Margin;
        }

        static bool IsOutsideViewport(Layout layout, Vector2 ringCenter)
        {
            var min = layout.ViewportTopLeft;
            var max = min + layout.SurfaceSize;
            float inset = OffScreenInset(layout);
            return ringCenter.X < min.X + inset
                || ringCenter.X > max.X - inset
                || ringCenter.Y < min.Y + inset
                || ringCenter.Y > max.Y - inset;
        }

        // An arrow pinned to the viewport edge, pointing toward the off-screen
        // ring. Position = clamp(ringCenter) inside the inset rectangle, so it
        // slides along the edge with the target.
        static void DrawOffScreenArrow(List<MySprite> sprites, Layout layout,
            Vector2 ringCenter, Color color)
        {
            var dir = ringCenter - layout.Center;
            if (dir.LengthSquared() < 1e-4f) return;

            var min = layout.ViewportTopLeft;
            var max = min + layout.SurfaceSize;
            float inset = OffScreenInset(layout);

            float x = MathHelper.Clamp(ringCenter.X, min.X + inset, max.X - inset);
            float y = MathHelper.Clamp(ringCenter.Y, min.Y + inset, max.Y - inset);

            // Triangle's pointy end is up (-Y). atan2(dy, dx) on screen coords
            // gives the CW rotation that aims +X at dir; π/2 more turns the
            // up-pointing default to point along dir.
            float angle = (float)Math.Atan2(dir.Y, dir.X) + HalfPi;
            float size = layout.BoreSize * 1.5f;

            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "Triangle",
                Position = new Vector2(x, y),
                Size = new Vector2(size, size),
                Color = color,
                RotationOrScale = angle,
                Alignment = TextAlignment.CENTER
            });
        }

        // Two AH_BoreSight chevrons flanking the rim at the given roll angle
        // (0 = top, +ve CW): one just inside the rim pointing OUTWARD, one just
        // outside pointing INWARD. Their tips align radially through the rim.
        //
        // RollVerticalNudge shifts the pair down a few px to compensate for
        // the visual offset between the AH_BoreSight sprite's bounding box
        // and its drawn chevron content.
        static void DrawRollChevronPair(List<MySprite> sprites, Layout layout,
            double angle, Color color)
        {
            float boreOff = layout.BoreSize * 0.5f + layout.TipGap;
            float rIn = layout.ReticleRadius - boreOff;
            float rOut = layout.ReticleRadius + boreOff;

            float dirX = (float)Math.Sin(angle);
            float dirY = -(float)Math.Cos(angle);

            var nudge = new Vector2(0f, layout.RollVerticalNudge);

            // Inside chevron: default ">" rotated by (angle - π/2) points along (sinθ, -cosθ).
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = layout.Center + new Vector2(dirX * rIn, dirY * rIn) + nudge,
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = color,
                RotationOrScale = (float)(angle - Math.PI / 2.0),
                Alignment = TextAlignment.CENTER
            });

            // Outside chevron: default ">" rotated by (angle + π/2) points along (-sinθ, cosθ).
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXTURE,
                Data = "AH_BoreSight",
                Position = layout.Center + new Vector2(dirX * rOut, dirY * rOut) + nudge,
                Size = new Vector2(layout.BoreSize, layout.BoreSize),
                Color = color,
                RotationOrScale = (float)(angle + Math.PI / 2.0),
                Alignment = TextAlignment.CENTER
            });
        }

        // Range top left, closure rate (positive = approaching) top right.
        static void DrawNumerics(List<MySprite> sprites, Layout layout, double range, float closureMps, Color color)
        {
            DrawText(sprites,
                layout.ViewportTopLeft + new Vector2(layout.Margin, layout.Margin),
                "RNG " + range.ToString("F2") + " m",
                color, layout.NumericTextScale, TextAlignment.LEFT);

            DrawText(sprites,
                layout.ViewportTopLeft + new Vector2(layout.SurfaceSize.X - layout.Margin, layout.Margin),
                "CLO " + closureMps.ToString("+0.00;-0.00; 0.00") + " m/s",
                color, layout.NumericTextScale, TextAlignment.RIGHT);
        }

        static void DrawText(List<MySprite> sprites, Vector2 position, string text,
            Color color, float scale, TextAlignment alignment)
        {
            sprites.Add(new MySprite
            {
                Type = SpriteType.TEXT,
                Data = text,
                Position = position,
                RotationOrScale = scale,
                Color = color,
                Alignment = alignment,
                FontId = FontId
            });
        }

        // A centered alert/status string; returns the scale used after
        // auto-fit. Text that would overflow the panel at the requested scale
        // is scaled down to fit, so long labels like "NO PILOT REFERENCE" stay
        // whole on small corner LCDs. DrawSubtext takes the returned scale so a
        // hint line tracks the parent's actual rendered height.
        float DrawCenteredText(List<MySprite> sprites, Layout layout, string text, Color color, float scale)
        {
            float effectiveScale = FitToWidth(text, scale, layout.SurfaceSize.X - 2f * layout.Margin);
            // The vertical nudge tracks the rendered scale, so a scaled-down
            // label stays centred on the reticle middle.
            float nudge = effectiveScale * FontHalfHeightPx;
            DrawOutlinedText(sprites, layout.Center - new Vector2(0f, nudge), text, color, effectiveScale);
            return effectiveScale;
        }

        // The scale at which the text fits availableWidth: the requested scale
        // when it already fits, or when measurement gives a non-positive width
        // (which happens briefly during surface init).
        float FitToWidth(string text, float scale, float availableWidth)
        {
            if (availableWidth <= 0f) return scale;
            var measured = _measureWidth(text, scale);
            if (measured <= 0f || measured <= availableWidth) return scale;
            return scale * (availableWidth / measured);
        }

        // Short troubleshooting hint under "NO TARGET". Null means no hint:
        // Unknown means no foreign grids were seen in range, so there is
        // nothing actionable to say beyond "NO TARGET" itself.
        //
        // "no usable connectors" rather than "not configured": UseForDocking
        // is on by default, so the common causes are connectors that are
        // already docked, damaged, or unpowered.
        static string NoTargetHint(NoTargetReason reason)
        {
            switch (reason)
            {
                case NoTargetReason.NoAntennaLink: return "no antenna link";
                case NoTargetReason.NotConfigured: return "no usable connectors";
                case NoTargetReason.WrongOrientation: return "wrong orientation";
                default: return null;
            }
        }

        // The hint below the alert. parentEffectiveScale is the scale
        // DrawCenteredText used after its own auto-fit, so the subtext sits
        // just under the rendered parent. The subtext itself also auto-fits.
        void DrawSubtext(List<MySprite> sprites, Layout layout, string text, Color color, float parentEffectiveScale)
        {
            float effectiveScale = FitToWidth(text, layout.SubtextScale, layout.SurfaceSize.X - 2f * layout.Margin);
            float parentBottomFromCenter = parentEffectiveScale * FontHalfHeightPx;
            float gap = effectiveScale * 4f;
            float y = layout.Center.Y + parentBottomFromCenter + gap;
            DrawOutlinedText(sprites, new Vector2(layout.Center.X, y), text, color, effectiveScale);
        }
    }
}
