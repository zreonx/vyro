package com.vyro.core.designsystem.theme

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Shapes
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.Immutable
import androidx.compose.runtime.ReadOnlyComposable
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.vyro.core.model.ThemeMode

// Palette sampled from VYRO icon (ADR-006) + minimalist UI neutral scales
object VyroColors {
    val BrandCoral = Color(0xFFFB5B4C)
    val BrandCrimson = Color(0xFFFA2F43)
    val BrandDeepFold = Color(0xFFEC1139)

    // Light theme (brand accent tuned for >= 4.5:1 contrast with white text)
    val LightBackground = Color(0xFFFAFAFA)
    val LightSurface = Color(0xFFFFFFFF)
    val LightSurfaceVariant = Color(0xFFF3F4F6)
    val LightOnBackground = Color(0xFF111318)
    val LightTextSecondary = Color(0xFF5F6673)
    val LightBorder = Color(0xFFE5E7EB)
    val LightPrimary = Color(0xFFE0283B)
    val LightSuccess = Color(0xFF15803D)
    val LightWarning = Color(0xFFB45309)
    val LightError = Color(0xFFDC2626)

    // Dark theme (surface matches icon squircle #151618)
    val DarkBackground = Color(0xFF0E0F12)
    val DarkSurface = Color(0xFF151618)
    val DarkSurfaceVariant = Color(0xFF1E2025)
    val DarkOnBackground = Color(0xFFF5F6F8)
    val DarkTextSecondary = Color(0xFF9CA3AF)
    val DarkBorder = Color(0xFF262930)
    val DarkPrimary = Color(0xFFFA3F47)
    val DarkSuccess = Color(0xFF4ADE80)
    val DarkWarning = Color(0xFFFBBF24)
    val DarkError = Color(0xFFF87171)
}

@Immutable
data class VyroExtendedColors(
    val border: Color,
    val textSecondary: Color,
    val success: Color,
    val warning: Color,
    val isDark: Boolean
)

@Immutable
data class VyroSpacing(
    val xs: Dp = 4.dp,
    val sm: Dp = 8.dp,
    val md: Dp = 12.dp,
    val lg: Dp = 16.dp,
    val xl: Dp = 20.dp,
    val xxl: Dp = 24.dp,
    val xxxl: Dp = 32.dp
)

val LocalVyroColors = staticCompositionLocalOf {
    VyroExtendedColors(
        border = VyroColors.LightBorder,
        textSecondary = VyroColors.LightTextSecondary,
        success = VyroColors.LightSuccess,
        warning = VyroColors.LightWarning,
        isDark = false
    )
}

val LocalVyroSpacing = staticCompositionLocalOf { VyroSpacing() }

private val VyroLightColorScheme = lightColorScheme(
    primary = VyroColors.LightPrimary,
    onPrimary = Color.White,
    primaryContainer = Color(0xFFFFE5E7),
    onPrimaryContainer = Color(0xFF410008),
    secondary = VyroColors.LightTextSecondary,
    onSecondary = Color.White,
    background = VyroColors.LightBackground,
    onBackground = VyroColors.LightOnBackground,
    surface = VyroColors.LightSurface,
    onSurface = VyroColors.LightOnBackground,
    surfaceVariant = VyroColors.LightSurfaceVariant,
    onSurfaceVariant = VyroColors.LightTextSecondary,
    outline = VyroColors.LightBorder,
    outlineVariant = VyroColors.LightBorder,
    error = VyroColors.LightError,
    onError = Color.White
)

private val VyroDarkColorScheme = darkColorScheme(
    primary = VyroColors.DarkPrimary,
    onPrimary = Color.White,
    primaryContainer = Color(0xFF3E1418),
    onPrimaryContainer = Color(0xFFFFDAD9),
    secondary = VyroColors.DarkTextSecondary,
    onSecondary = VyroColors.DarkBackground,
    background = VyroColors.DarkBackground,
    onBackground = VyroColors.DarkOnBackground,
    surface = VyroColors.DarkSurface,
    onSurface = VyroColors.DarkOnBackground,
    surfaceVariant = VyroColors.DarkSurfaceVariant,
    onSurfaceVariant = VyroColors.DarkTextSecondary,
    outline = VyroColors.DarkBorder,
    outlineVariant = VyroColors.DarkBorder,
    error = VyroColors.DarkError,
    onError = VyroColors.DarkBackground
)

val VyroTypography = Typography(
    displayMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Bold,
        fontSize = 32.sp,
        lineHeight = 38.sp,
        letterSpacing = (-0.5).sp
    ),
    headlineSmall = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.SemiBold,
        fontSize = 22.sp,
        lineHeight = 28.sp,
        letterSpacing = (-0.25).sp
    ),
    titleMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.SemiBold,
        fontSize = 17.sp,
        lineHeight = 24.sp
    ),
    bodyLarge = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 16.sp,
        lineHeight = 24.sp
    ),
    bodyMedium = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Normal,
        fontSize = 14.sp,
        lineHeight = 21.sp
    ),
    labelLarge = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.SemiBold,
        fontSize = 13.sp,
        lineHeight = 18.sp
    ),
    labelSmall = TextStyle(
        fontFamily = FontFamily.SansSerif,
        fontWeight = FontWeight.Medium,
        fontSize = 11.sp,
        lineHeight = 16.sp
    )
)

val VyroShapes = Shapes(
    small = RoundedCornerShape(8.dp),
    medium = RoundedCornerShape(12.dp),
    large = RoundedCornerShape(16.dp),
    extraLarge = RoundedCornerShape(24.dp)
)

@Composable
fun VyroTheme(
    themeMode: ThemeMode = ThemeMode.SYSTEM,
    content: @Composable () -> Unit
) {
    val useDarkTheme = when (themeMode) {
        ThemeMode.SYSTEM -> isSystemInDarkTheme()
        ThemeMode.LIGHT -> false
        ThemeMode.DARK -> true
    }

    val colorScheme = if (useDarkTheme) VyroDarkColorScheme else VyroLightColorScheme
    val extendedColors = if (useDarkTheme) {
        VyroExtendedColors(
            border = VyroColors.DarkBorder,
            textSecondary = VyroColors.DarkTextSecondary,
            success = VyroColors.DarkSuccess,
            warning = VyroColors.DarkWarning,
            isDark = true
        )
    } else {
        VyroExtendedColors(
            border = VyroColors.LightBorder,
            textSecondary = VyroColors.LightTextSecondary,
            success = VyroColors.LightSuccess,
            warning = VyroColors.LightWarning,
            isDark = false
        )
    }

    CompositionLocalProvider(
        LocalVyroColors provides extendedColors,
        LocalVyroSpacing provides VyroSpacing()
    ) {
        MaterialTheme(
            colorScheme = colorScheme,
            typography = VyroTypography,
            shapes = VyroShapes,
            content = content
        )
    }
}

object VyroThemeTokens {
    val colors: VyroExtendedColors
        @Composable
        @ReadOnlyComposable
        get() = LocalVyroColors.current

    val spacing: VyroSpacing
        @Composable
        @ReadOnlyComposable
        get() = LocalVyroSpacing.current
}
