using Android.Animation;
using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Views.Animations;
using Android.Widget;
using System;
using System.Collections.Generic;

namespace WinPlayInstaller
{
    // C#/.NET Android port of the LiquidGlassUI design tokens and surface language.
    // Source: https://github.com/Wei-Zhang09/LiquidGlassUI (MIT)
    // Tokens: packages/tokens/tokens.json
    internal enum LiquidGlassLevel
    {
        Plain,
        Regular,
        Elevated,
        Focused
    }

    internal static class LiquidGlassTokens
    {
        public static readonly Color DarkTint = Color.Argb(26, 255, 255, 255);
        public static readonly Color DarkTintStrong = Color.Argb(51, 255, 255, 255);
        public static readonly Color DarkHighlight = Color.Argb(97, 255, 255, 255);
        public static readonly Color DarkShadow = Color.Argb(115, 0, 0, 0);
        public static readonly Color DarkInnerShadow = Color.Argb(56, 0, 0, 0);
        public static readonly Color DarkSurface = Color.Argb(15, 255, 255, 255);
        public static readonly Color DarkOverlay = Color.Argb(173, 0, 0, 0);
        public static readonly Color DarkSurfaceModal = Color.Argb(219, 31, 38, 51);

        public static readonly Color LightTint = Color.Argb(38, 255, 255, 255);
        public static readonly Color LightTintStrong = Color.Argb(71, 255, 255, 255);
        public static readonly Color LightHighlight = Color.Argb(179, 255, 255, 255);
        public static readonly Color LightShadow = Color.Argb(46, 33, 48, 61);
        public static readonly Color LightInnerShadow = Color.Argb(26, 102, 128, 150);
        public static readonly Color LightSurface = Color.Argb(31, 255, 255, 255);
        public static readonly Color LightOverlay = Color.Argb(140, 18, 26, 36);
        public static readonly Color LightSurfaceModal = Color.Argb(209, 255, 255, 255);

        public const float RadiusSm = 10f;
        public const float RadiusMd = 18f;
        public const float RadiusLg = 26f;
        public const float RadiusXl = 32f;

        public const float BlurNone = 0f;
        public const float BlurSubtle = 2f;
        public const float BlurRegular = 6f;
        public const float BlurHeavy = 14f;

        public const float BezelWidth = 22f;
        public const float DisplacementScale = 70f;
        public const float Ior = 1.6f;
        public const float Dispersion = 2f;
        public const float Saturation = 180f;
        public const float Elasticity = 0.15f;
        public const float CornerSmoothing = 0.6f;
        public const float RefractionHeight = 12f;
        public const float RefractionAmount = 24f;
        public const float MaxBezelRatio = 0.08f;
        public const float MaxBezelHardCap = 10f;
        public const float RefractionAmountRatio = 2f;

        public const float LightingAngle = 45f;
        public const float HighlightWidth = 0.5f;
        public const float HighlightAlpha = 1f;
        public const float SpecularSharpness = 3f;
        public const float SpecularOpacity = 0.85f;

        public const int MotionFast = 150;
        public const int MotionRegular = 250;
        public const int MotionSlow = 400;

        public static readonly Color BackdropTop = Color.Rgb(9, 14, 34);
        public static readonly Color BackdropMid = Color.Rgb(45, 29, 92);
        public static readonly Color BackdropBottom = Color.Rgb(8, 58, 82);
        public static readonly Color TextPrimary = Color.Rgb(240, 246, 255);
        public static readonly Color TextSecondary = Color.Rgb(188, 204, 230);
        public static readonly Color Accent = Color.Rgb(125, 211, 252);
        public static readonly Color AccentStrong = Color.Rgb(56, 189, 248);
        public static readonly Color Warning = Color.Rgb(253, 224, 71);
        public static readonly Color LogText = Color.Rgb(134, 239, 172);
        public static readonly Color InputText = Color.Rgb(240, 246, 255);
    }

    internal sealed class LiquidGlassDrawable : Drawable
    {
        readonly LiquidGlassLevel _level;
        readonly float _radiusPx;
        readonly float _density;
        readonly Paint _fill = new Paint(PaintFlags.AntiAlias);
        readonly Paint _rim = new Paint(PaintFlags.AntiAlias);
        readonly Paint _highlight = new Paint(PaintFlags.AntiAlias);
        readonly Paint _specular = new Paint(PaintFlags.AntiAlias);
        readonly RectF _rect = new RectF();
        readonly Path _clipPath = new Path();
        bool _pressed;
        bool _enabled = true;
        int _alpha = 255;

        public bool IsInput { get; set; }

        public LiquidGlassDrawable(LiquidGlassLevel level, float radiusPx, float density)
        {
            _level = level;
            _radiusPx = radiusPx;
            _density = density;
            _rim.SetStyle(Paint.Style.Stroke);
            _highlight.SetStyle(Paint.Style.Stroke);
            _specular.SetStyle(Paint.Style.Stroke);
        }

        public override bool IsStateful => true;
        public override int Opacity => (int)Format.Translucent;

        public override void SetAlpha(int alpha)
        {
            if (_alpha == alpha) return;
            _alpha = alpha;
            InvalidateSelf();
        }

        public override void SetColorFilter(ColorFilter colorFilter)
        {
        }

        public override bool SetState(int[] stateSet)
        {
            var pressed = false;
            var enabled = true;
            if (stateSet != null)
            {
                foreach (var state in stateSet)
                {
                    if (state == Android.Resource.Attribute.StatePressed) pressed = true;
                    else if (state == -Android.Resource.Attribute.StateEnabled) enabled = false;
                }
            }
            if (pressed == _pressed && enabled == _enabled) return false;
            _pressed = pressed;
            _enabled = enabled;
            InvalidateSelf();
            return true;
        }

        public float ScaledRefractionHeightPx(float widthPx, float heightPx)
        {
            if (widthPx <= 0f || heightPx <= 0f) return 0f;
            var shortSide = Math.Min(widthPx, heightPx);
            var tokenPx = LiquidGlassTokens.RefractionHeight * _density;
            var hardCapPx = LiquidGlassTokens.MaxBezelHardCap * _density;
            return Math.Min(tokenPx, Math.Min(shortSide * LiquidGlassTokens.MaxBezelRatio, hardCapPx));
        }

        Color LevelTop()
        {
            if (IsInput) return _pressed ? Color.Argb(116, 18, 28, 54) : Color.Argb(108, 6, 12, 30);
            if (!_enabled) return Color.Argb(14, 255, 255, 255);
            if (_pressed) return Color.Argb(86, 186, 230, 253);
            switch (_level)
            {
                case LiquidGlassLevel.Plain: return Color.Argb(22, 255, 255, 255);
                case LiquidGlassLevel.Elevated: return Color.Argb(42, 255, 255, 255);
                case LiquidGlassLevel.Focused: return Color.Argb(58, 186, 230, 253);
                default: return Color.Argb(32, 255, 255, 255);
            }
        }

        Color LevelBottom()
        {
            if (IsInput) return _pressed ? Color.Argb(70, 12, 20, 42) : Color.Argb(58, 6, 12, 30);
            if (!_enabled) return Color.Argb(6, 255, 255, 255);
            if (_pressed) return Color.Argb(40, 56, 189, 248);
            switch (_level)
            {
                case LiquidGlassLevel.Plain: return Color.Argb(8, 255, 255, 255);
                case LiquidGlassLevel.Elevated: return Color.Argb(16, 255, 255, 255);
                case LiquidGlassLevel.Focused: return Color.Argb(26, 56, 189, 248);
                default: return Color.Argb(12, 255, 255, 255);
            }
        }

        public override void Draw(Canvas canvas)
        {
            var bounds = Bounds;
            var w = bounds.Width();
            var h = bounds.Height();
            if (w <= 0 || h <= 0) return;

            _rect.Set(0, 0, w, h);
            var radius = Math.Min(_radiusPx, Math.Min(w, h) * 0.5f);
            _clipPath.Reset();
            _clipPath.AddRoundRect(_rect, radius, radius, Path.Direction.Cw);

            canvas.Save();
            canvas.ClipPath(_clipPath);

            _fill.SetStyle(Paint.Style.Fill);
            _fill.SetShader(new LinearGradient(0, 0, w, h,
                new[] { LevelTop().ToArgb(), LevelBottom().ToArgb() },
                new[] { 0f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRect(0, 0, w, h, _fill);

            var bezel = ScaledRefractionHeightPx(w, h);
            if (bezel > 0.01f)
            {
                var band = Math.Max(1f, bezel * 0.45f);
                var inset = band * 0.5f;
                var insetRect = new RectF(inset, inset, w - inset, h - inset);
                var insetRadius = Math.Max(0f, radius - inset);

                // 45° top-left specular band (lighting.angle / highlight tokens)
                _highlight.StrokeWidth = band;
                _highlight.SetShader(new LinearGradient(0, 0, w, h,
                    new[]
                    {
                        Color.Argb(135, 255, 255, 255).ToArgb(),
                        Color.Argb(36, 186, 230, 253).ToArgb(),
                        Color.Argb(0, 255, 255, 255).ToArgb()
                    },
                    new[] { 0f, 0.35f, 1f }, Shader.TileMode.Clamp));
                canvas.DrawRoundRect(insetRect, insetRadius, insetRadius, _highlight);

                // bottom-right inner shadow (shadow.innerShadow tokens)
                _rim.StrokeWidth = band;
                _rim.SetShader(new LinearGradient(0, 0, w, h,
                    new[]
                    {
                        Color.Argb(0, 0, 0, 0).ToArgb(),
                        Color.Argb(0, 0, 0, 0).ToArgb(),
                        Color.Argb(88, 0, 0, 0).ToArgb()
                    },
                    new[] { 0f, 0.55f, 1f }, Shader.TileMode.Clamp));
                canvas.DrawRoundRect(insetRect, insetRadius, insetRadius, _rim);
            }

            // 1px glass rim with directional sheen (highlight tokens)
            _specular.StrokeWidth = Math.Max(1f, 0.9f * _density);
            var edgeRect = new RectF(0.5f, 0.5f, w - 0.5f, h - 0.5f);
            var edgeRadius = Math.Max(0f, radius - 0.5f);
            _specular.SetShader(new LinearGradient(0, 0, w, h,
                new[]
                {
                    Color.Argb(138, 255, 255, 255).ToArgb(),
                    Color.Argb(30, 255, 255, 255).ToArgb(),
                    Color.Argb(74, 255, 255, 255).ToArgb()
                },
                new[] { 0f, 0.48f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRoundRect(edgeRect, edgeRadius, edgeRadius, _specular);

            canvas.Restore();
        }
    }

    internal enum FlatIconKind
    {
        Install,
        Tools,
        Apps,
        Recent,
        Log,
        Lock
    }

    // Flat monochrome line icon: single stroke color, no gradient/shadow/emoji.
    internal sealed class FlatIconView : Android.Views.View
    {
        readonly FlatIconKind _kind;
        readonly float _density;
        readonly Paint _paint = new Paint(PaintFlags.AntiAlias);
        Color _iconColor = LiquidGlassTokens.TextSecondary;
        readonly RectF _arcRect = new RectF();
        readonly Path _path = new Path();

        public FlatIconView(Context context, FlatIconKind kind) : base(context)
        {
            _kind = kind;
            _density = context?.Resources?.DisplayMetrics?.Density ?? 1f;
            _paint.StrokeCap = Paint.Cap.Round;
            _paint.StrokeJoin = Paint.Join.Round;
        }

        public void SetIconColor(Color color)
        {
            if (_iconColor == color) return;
            _iconColor = color;
            Invalidate();
        }

        protected override void OnDraw(Canvas canvas)
        {
            base.OnDraw(canvas);
            var w = (float)Width;
            var h = (float)Height;
            if (w <= 0 || h <= 0) return;

            _paint.Color = _iconColor;
            _paint.StrokeWidth = Math.Min(2.1f * _density, Math.Min(w, h) * 0.12f);
            _paint.SetStyle(Paint.Style.Stroke);

            switch (_kind)
            {
                case FlatIconKind.Install:
                    canvas.DrawLine(w * 0.5f, h * 0.16f, w * 0.5f, h * 0.6f, _paint);
                    canvas.DrawLine(w * 0.34f, h * 0.44f, w * 0.5f, h * 0.61f, _paint);
                    canvas.DrawLine(w * 0.66f, h * 0.44f, w * 0.5f, h * 0.61f, _paint);
                    _path.Reset();
                    _path.MoveTo(w * 0.18f, h * 0.64f);
                    _path.LineTo(w * 0.18f, h * 0.8f);
                    _path.LineTo(w * 0.82f, h * 0.8f);
                    _path.LineTo(w * 0.82f, h * 0.64f);
                    canvas.DrawPath(_path, _paint);
                    break;
                case FlatIconKind.Tools:
                    canvas.DrawLine(w * 0.18f, h * 0.26f, w * 0.82f, h * 0.26f, _paint);
                    canvas.DrawLine(w * 0.18f, h * 0.5f, w * 0.82f, h * 0.5f, _paint);
                    canvas.DrawLine(w * 0.18f, h * 0.74f, w * 0.82f, h * 0.74f, _paint);
                    canvas.DrawCircle(w * 0.38f, h * 0.26f, w * 0.065f, _paint);
                    canvas.DrawCircle(w * 0.64f, h * 0.5f, w * 0.065f, _paint);
                    canvas.DrawCircle(w * 0.32f, h * 0.74f, w * 0.065f, _paint);
                    break;
                case FlatIconKind.Apps:
                    var cell = w * 0.235f;
                    var gap = w * 0.095f;
                    var r = w * 0.045f;
                    canvas.DrawRoundRect(new RectF(w * 0.2f, h * 0.2f, w * 0.2f + cell, h * 0.2f + cell), r, r, _paint);
                    canvas.DrawRoundRect(new RectF(w * 0.2f + cell + gap, h * 0.2f, w * 0.2f + cell * 2 + gap, h * 0.2f + cell), r, r, _paint);
                    canvas.DrawRoundRect(new RectF(w * 0.2f, h * 0.2f + cell + gap, w * 0.2f + cell, h * 0.2f + cell * 2 + gap), r, r, _paint);
                    canvas.DrawRoundRect(new RectF(w * 0.2f + cell + gap, h * 0.2f + cell + gap, w * 0.2f + cell * 2 + gap, h * 0.2f + cell * 2 + gap), r, r, _paint);
                    break;
                case FlatIconKind.Recent:
                    canvas.DrawCircle(w * 0.5f, h * 0.5f, w * 0.32f, _paint);
                    canvas.DrawLine(w * 0.5f, h * 0.28f, w * 0.5f, h * 0.5f, _paint);
                    canvas.DrawLine(w * 0.5f, h * 0.5f, w * 0.65f, h * 0.59f, _paint);
                    break;
                case FlatIconKind.Log:
                    var docR = w * 0.07f;
                    canvas.DrawRoundRect(new RectF(w * 0.24f, h * 0.14f, w * 0.76f, h * 0.86f), docR, docR, _paint);
                    canvas.DrawLine(w * 0.36f, h * 0.34f, w * 0.64f, h * 0.34f, _paint);
                    canvas.DrawLine(w * 0.36f, h * 0.5f, w * 0.64f, h * 0.5f, _paint);
                    canvas.DrawLine(w * 0.36f, h * 0.66f, w * 0.56f, h * 0.66f, _paint);
                    break;
                case FlatIconKind.Lock:
                    canvas.DrawRoundRect(new RectF(w * 0.24f, h * 0.46f, w * 0.76f, h * 0.84f), w * 0.07f, w * 0.07f, _paint);
                    _arcRect.Set(w * 0.32f, h * 0.16f, w * 0.68f, h * 0.54f);
                    canvas.DrawArc(_arcRect, 180f, 180f, false, _paint);
                    canvas.DrawLine(w * 0.34f, h * 0.35f, w * 0.34f, h * 0.48f, _paint);
                    canvas.DrawLine(w * 0.66f, h * 0.35f, w * 0.66f, h * 0.48f, _paint);
                    _paint.SetStyle(Paint.Style.Fill);
                    canvas.DrawCircle(w * 0.5f, h * 0.64f, w * 0.04f, _paint);
                    break;
            }
        }
    }

    internal sealed class LiquidFlatPillDrawable : Drawable
    {
        readonly Paint _fill = new Paint(PaintFlags.AntiAlias);
        readonly Paint _stroke = new Paint(PaintFlags.AntiAlias);
        readonly float _radiusPx;
        readonly RectF _rect = new RectF();

        public LiquidFlatPillDrawable(float radiusPx, float density)
        {
            _radiusPx = radiusPx;
            _fill.Color = Color.Argb(52, 125, 211, 252);
            _stroke.SetStyle(Paint.Style.Stroke);
            _stroke.StrokeWidth = Math.Max(1f, density);
            _stroke.Color = Color.Argb(58, 255, 255, 255);
        }

        public override int Opacity => (int)Format.Translucent;

        public override void SetAlpha(int alpha)
        {
        }

        public override void SetColorFilter(ColorFilter colorFilter)
        {
        }

        public override void Draw(Canvas canvas)
        {
            var w = (float)Bounds.Width();
            var h = (float)Bounds.Height();
            if (w <= 0 || h <= 0) return;
            var r = Math.Min(_radiusPx, Math.Min(w, h) * 0.5f);
            _rect.Set(0.5f, 0.5f, w - 0.5f, h - 0.5f);
            canvas.DrawRoundRect(_rect, r, r, _fill);
            canvas.DrawRoundRect(_rect, r, r, _stroke);
        }
    }

    internal sealed class LiquidBackdropDrawable : Drawable
    {
        readonly Paint _paint = new Paint(PaintFlags.AntiAlias);
        readonly Paint _glow = new Paint(PaintFlags.AntiAlias);

        public override int Opacity => (int)Format.Opaque;

        public override void SetAlpha(int alpha)
        {
        }

        public override void SetColorFilter(ColorFilter colorFilter)
        {
        }

        public override void Draw(Canvas canvas)
        {
            var bounds = Bounds;
            var w = bounds.Width();
            var h = bounds.Height();
            if (w <= 0 || h <= 0) return;

            _paint.SetShader(new LinearGradient(0, 0, w, h,
                new[] { LiquidGlassTokens.BackdropTop.ToArgb(), LiquidGlassTokens.BackdropMid.ToArgb(), LiquidGlassTokens.BackdropBottom.ToArgb() },
                new[] { 0f, 0.52f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRect(0, 0, w, h, _paint);

            var shortSide = Math.Min(w, h);
            _glow.SetShader(new RadialGradient(w * 0.84f, h * 0.12f, shortSide * 0.58f,
                new[] { Color.Argb(78, 125, 211, 252).ToArgb(), Color.Argb(0, 125, 211, 252).ToArgb() },
                new[] { 0f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRect(0, 0, w, h, _glow);

            _glow.SetShader(new RadialGradient(w * 0.12f, h * 0.9f, shortSide * 0.55f,
                new[] { Color.Argb(70, 168, 85, 247).ToArgb(), Color.Argb(0, 168, 85, 247).ToArgb() },
                new[] { 0f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRect(0, 0, w, h, _glow);

            _glow.SetShader(new RadialGradient(w * 0.55f, h * 0.45f, shortSide * 0.42f,
                new[] { Color.Argb(34, 94, 234, 212).ToArgb(), Color.Argb(0, 94, 234, 212).ToArgb() },
                new[] { 0f, 1f }, Shader.TileMode.Clamp));
            canvas.DrawRect(0, 0, w, h, _glow);
        }
    }

    internal static class LiquidGlassUi
    {
        public static int Dp(Context context, float dp)
        {
            if (context == null) return (int)dp;
            return (int)(dp * context.Resources.DisplayMetrics.Density + 0.5f);
        }

        public static LiquidGlassDrawable CreateDrawable(Context context, LiquidGlassLevel level, float radiusDp)
        {
            var density = context.Resources.DisplayMetrics.Density;
            return new LiquidGlassDrawable(level, radiusDp * density, density);
        }

        public static Drawable CreateFlatPill(Context context, float radiusDp)
        {
            var density = context?.Resources?.DisplayMetrics?.Density ?? 1f;
            return new LiquidFlatPillDrawable(radiusDp * density, density);
        }

        public static Drawable CreateBackdrop() => new LiquidBackdropDrawable();

        public static void ApplyWindow(Activity activity)
        {
            var window = activity?.Window;
            if (window == null) return;
#pragma warning disable CA1422
            window.SetStatusBarColor(LiquidGlassTokens.BackdropTop);
            window.SetNavigationBarColor(LiquidGlassTokens.BackdropTop);
#pragma warning restore CA1422
            window.SetBackgroundDrawable(CreateBackdrop());
        }

        public static void ApplyPanel(Android.Views.View view, LiquidGlassLevel level = LiquidGlassLevel.Regular, float radiusDp = LiquidGlassTokens.RadiusLg)
        {
            if (view == null) return;
            view.Background = CreateDrawable(view.Context, level, radiusDp);
            view.Elevation = Dp(view.Context, ElevationDp(level));
            view.ClipToOutline = true;
        }

        public static void ApplyButton(Button button, LiquidGlassLevel level = LiquidGlassLevel.Regular)
        {
            if (button == null) return;
            var ctx = button.Context;
            button.Background = CreateDrawable(ctx, level, LiquidGlassTokens.RadiusMd);
            button.SetTextColor(LiquidGlassTokens.TextPrimary);
            button.SetAllCaps(false);
            button.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f);
            button.SetPadding(Dp(ctx, 14), Dp(ctx, 10), Dp(ctx, 14), Dp(ctx, 10));
            button.SetMinimumHeight(Dp(ctx, 44));
            button.Elevation = Dp(ctx, 3);
            LiquidGlassMotion.AttachPressFeedback(button);
        }

        public static void ApplyInput(EditText input)
        {
            if (input == null) return;
            var ctx = input.Context;
            var drawable = CreateDrawable(ctx, LiquidGlassLevel.Plain, LiquidGlassTokens.RadiusMd);
            drawable.IsInput = true;
            input.Background = drawable;
            input.SetTextColor(LiquidGlassTokens.InputText);
            input.SetHintTextColor(LiquidGlassTokens.TextSecondary);
            input.SetPadding(Dp(ctx, 14), Dp(ctx, 10), Dp(ctx, 14), Dp(ctx, 10));
            input.Elevation = 0;
        }

        public static void ApplyCheckBox(CheckBox checkBox)
        {
            if (checkBox == null) return;
            checkBox.SetTextColor(LiquidGlassTokens.TextPrimary);
            try { checkBox.ButtonTintList = ColorStateList.ValueOf(LiquidGlassTokens.Accent); } catch { }
        }

        public static void ApplyControls(Android.Views.View view)
        {
            if (view == null) return;
            if (view is CheckBox checkBox) ApplyCheckBox(checkBox);
            else if (view is EditText editText && !(view is Button)) ApplyInput(editText);
            else if (view is Button button) ApplyButton(button);

            if (view is ViewGroup group)
            {
                for (int i = 0; i < group.ChildCount; i++) ApplyControls(group.GetChildAt(i));
            }
        }

        static float ElevationDp(LiquidGlassLevel level)
        {
            switch (level)
            {
                case LiquidGlassLevel.Plain: return 0f;
                case LiquidGlassLevel.Elevated: return 8f;
                case LiquidGlassLevel.Focused: return 6f;
                default: return 4f;
            }
        }
    }

    internal static class LiquidGlassMotion
    {
        public static IInterpolator EaseOut { get; } = new PathInterpolator(0f, 0f, 0.2f, 1f);
        public static IInterpolator EaseIn { get; } = new PathInterpolator(0.4f, 0f, 1f, 1f);
        public static IInterpolator Spring { get; } = new PathInterpolator(0.34f, 1.56f, 0.64f, 1f);
        public static IInterpolator SoftSpring { get; } = new PathInterpolator(0.34f, 1.32f, 0.64f, 1f);

        public static bool AnimationsEnabled(Context context)
        {
            if (context == null) return true;
            try
            {
                var scale = Android.Provider.Settings.Global.GetFloat(
                    context.ContentResolver, "animator_duration_scale", 1f);
                return scale > 0.01f;
            }
            catch { return true; }
        }

        public static void AttachPressFeedback(Android.Views.View view, float pressedScale = 0.97f)
        {
            if (view == null) return;
            if (view.Tag != null && view.Tag.ToString() == "lg-press-motion") return;
            view.Tag = new Java.Lang.String("lg-press-motion");
            view.Touch += (s, e) =>
            {
                var action = e.Event?.ActionMasked;
                if (action == MotionEventActions.Down)
                    AnimateScale(view, pressedScale, 60, EaseOut);
                else if (action == MotionEventActions.Up || action == MotionEventActions.Cancel)
                    AnimateScale(view, 1f, 150, Spring);
                e.Handled = false;
            };
        }

        static void AnimateScale(Android.Views.View view, float scale, long duration, IInterpolator interpolator)
        {
            if (view == null || !view.Enabled || !AnimationsEnabled(view.Context)) return;
            view.Animate().Cancel();
            view.Animate().ScaleX(scale).ScaleY(scale)
                .SetDuration(duration).SetInterpolator(interpolator).Start();
        }

        public static void AnimateSelectedIcon(Android.Views.View icon)
        {
            if (icon == null || !AnimationsEnabled(icon.Context)) return;
            icon.Animate().Cancel();
            icon.Animate().ScaleX(0.72f).ScaleY(0.72f)
                .SetDuration(90).SetInterpolator(EaseOut)
                .WithEndAction(new Java.Lang.Runnable(() =>
                {
                    icon.Animate().ScaleX(1f).ScaleY(1f)
                        .SetDuration(150).SetInterpolator(Spring).Start();
                }))
                .Start();
        }

        static void AnimateColor(Context context, Action<Color> apply, Color from, Color to, int duration)
        {
            if (!AnimationsEnabled(context))
            {
                apply(to);
                return;
            }
            var animator = ValueAnimator.OfFloat(0f, 1f);
            animator.SetDuration(duration);
            animator.SetInterpolator(EaseOut);
            animator.Update += (s, e) =>
            {
                var t = (float)e.Animation.AnimatedFraction;
                apply(LerpColor(from, to, t));
            };
            animator.Start();
        }

        public static void AnimateTextColor(TextView view, Color from, Color to, int duration = LiquidGlassTokens.MotionRegular)
        {
            if (view == null) return;
            AnimateColor(view.Context, c => view.SetTextColor(c), from, to, duration);
        }

        public static void AnimateIconColor(FlatIconView view, Color from, Color to, int duration = LiquidGlassTokens.MotionRegular)
        {
            if (view == null) return;
            AnimateColor(view.Context, c => view.SetIconColor(c), from, to, duration);
        }

        static Color LerpColor(Color from, Color to, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            var a = from.ToArgb();
            var b = to.ToArgb();
            var aa = (int)(((a >> 24) & 0xFF) + (((b >> 24) & 0xFF) - ((a >> 24) & 0xFF)) * t);
            var rr = (int)(((a >> 16) & 0xFF) + (((b >> 16) & 0xFF) - ((a >> 16) & 0xFF)) * t);
            var gg = (int)(((a >> 8) & 0xFF) + (((b >> 8) & 0xFF) - ((a >> 8) & 0xFF)) * t);
            var bb = (int)((a & 0xFF) + ((b & 0xFF) - (a & 0xFF)) * t);
            return Color.Argb(aa, rr, gg, bb);
        }

        public static void AnimateTabIndicator(Android.Views.View indicator, float fromX, float toX, Action onDone = null)
        {
            if (indicator == null) return;
            if (!AnimationsEnabled(indicator.Context))
            {
                indicator.TranslationX = toX;
                indicator.ScaleX = 1f;
                indicator.ScaleY = 1f;
                onDone?.Invoke();
                return;
            }
            indicator.Animate().Cancel();
            var animator = ValueAnimator.OfFloat(0f, 1f);
            animator.SetDuration(LiquidGlassTokens.MotionSlow);
            animator.SetInterpolator(SoftSpring);
            animator.Update += (s, e) =>
            {
                var raw = (float)e.Animation.AnimatedFraction;
                var t = Math.Max(0f, Math.Min(1f, raw));
                indicator.TranslationX = fromX + (toX - fromX) * raw;
                var stretch = (float)Math.Sin(Math.PI * t);
                indicator.ScaleX = 1f + stretch * 0.18f;
                indicator.ScaleY = 1f - stretch * 0.08f;
            };
            animator.AnimationEnd += (s, e) =>
            {
                indicator.ScaleX = 1f;
                indicator.ScaleY = 1f;
                indicator.TranslationX = toX;
                onDone?.Invoke();
            };
            animator.Start();
        }

        public static void AnimatePageSwap(Android.Views.View oldPage, Android.Views.View newPage, int direction, int offsetDp = 30)
        {
            if (newPage == null) return;
            var ctx = newPage.Context;
            var offset = LiquidGlassUi.Dp(ctx, offsetDp);
            if (!AnimationsEnabled(ctx) || oldPage == null || oldPage == newPage)
            {
                if (oldPage != null && oldPage != newPage) oldPage.Visibility = Android.Views.ViewStates.Gone;
                newPage.Visibility = Android.Views.ViewStates.Visible;
                newPage.Alpha = 1f;
                newPage.TranslationX = 0f;
                return;
            }

            oldPage.Animate().Cancel();
            newPage.Animate().Cancel();
            var dir = direction == 0 ? 1 : direction;

            oldPage.Animate().Alpha(0f).TranslationX(-dir * offset * 0.4f)
                .SetDuration(LiquidGlassTokens.MotionFast).SetInterpolator(EaseIn)
                .WithEndAction(new Java.Lang.Runnable(() =>
                {
                    oldPage.Visibility = Android.Views.ViewStates.Gone;
                    oldPage.Alpha = 1f;
                    oldPage.TranslationX = 0f;
                }))
                .Start();

            newPage.Visibility = Android.Views.ViewStates.Visible;
            newPage.Alpha = 0f;
            newPage.TranslationX = dir * offset;
            newPage.Animate().Alpha(1f).TranslationX(0f)
                .SetDuration(LiquidGlassTokens.MotionRegular).SetInterpolator(EaseOut)
                .Start();
        }

        public static void AnimateStaggerIn(IList<Android.Views.View> views, int offsetYDp = 24, int intervalMs = 40, int startDelayMs = 0)
        {
            if (views == null || views.Count == 0) return;
            var ctx = views[0]?.Context;
            var animate = ctx != null && AnimationsEnabled(ctx);
            var offsetPx = ctx == null ? 0 : LiquidGlassUi.Dp(ctx, offsetYDp);
            for (int i = 0; i < views.Count; i++)
            {
                var view = views[i];
                if (view == null) continue;
                if (!animate)
                {
                    view.Alpha = 1f;
                    view.TranslationY = 0f;
                    continue;
                }
                view.Alpha = 0f;
                view.TranslationY = offsetPx;
                var delay = startDelayMs + Math.Min(i, 10) * intervalMs;
                view.PostDelayed(() =>
                {
                    view.Animate().Alpha(1f).TranslationY(0f)
                        .SetDuration(340).SetInterpolator(EaseOut).Start();
                }, delay);
            }
        }

        public static void AnimateGateCard(Android.Views.View card)
        {
            if (card == null) return;
            if (!AnimationsEnabled(card.Context))
            {
                card.Alpha = 1f;
                card.ScaleX = 1f;
                card.ScaleY = 1f;
                return;
            }
            card.Animate().Cancel();
            card.Alpha = 0f;
            card.ScaleX = 0.94f;
            card.ScaleY = 0.94f;
            card.Animate().Alpha(1f).ScaleX(1f).ScaleY(1f)
                .SetDuration(340).SetInterpolator(EaseOut).Start();
        }
    }
}
