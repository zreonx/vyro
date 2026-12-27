package com.vyro.app

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Explore
import androidx.compose.material.icons.filled.Home
import androidx.compose.material.icons.filled.Subscriptions
import androidx.compose.material.icons.filled.VideoLibrary
import androidx.compose.material.icons.outlined.Explore
import androidx.compose.material.icons.outlined.Home
import androidx.compose.material.icons.outlined.PlayArrow
import androidx.compose.material.icons.outlined.Subscriptions
import androidx.compose.material.icons.outlined.VideoLibrary
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.NavigationBar
import androidx.compose.material3.NavigationBarItem
import androidx.compose.material3.NavigationBarItemDefaults
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.unit.dp
import androidx.navigation.NavDestination.Companion.hasRoute
import androidx.navigation.NavDestination.Companion.hierarchy
import androidx.navigation.NavGraph.Companion.findStartDestination
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.currentBackStackEntryAsState
import androidx.navigation.compose.rememberNavController
import androidx.navigation.toRoute
import com.vyro.core.designsystem.theme.VyroThemeTokens
import com.vyro.core.navigation.AuthRoute
import com.vyro.core.navigation.ChannelRoute
import com.vyro.core.navigation.CreateChannelRoute
import com.vyro.core.navigation.ExploreRoute
import com.vyro.core.navigation.HomeRoute
import com.vyro.core.navigation.LibraryRoute
import com.vyro.core.navigation.NotificationsRoute
import com.vyro.core.navigation.ProfileRoute
import com.vyro.core.navigation.SearchRoute
import com.vyro.core.navigation.SettingsRoute
import com.vyro.core.navigation.ShortsRoute
import com.vyro.core.navigation.SubscriptionsRoute
import com.vyro.core.navigation.UploadRoute
import com.vyro.core.navigation.WatchRoute
import com.vyro.feature.authentication.AuthRoute as AuthScreenRoute
import com.vyro.feature.channel.ChannelRoute as ChannelScreenRoute
import com.vyro.feature.channel.CreateChannelRoute as CreateChannelScreenRoute
import com.vyro.feature.explore.ExploreRoute as ExploreScreenRoute
import com.vyro.feature.home.HomeRoute as HomeScreenRoute
import com.vyro.feature.library.LibraryRoute as LibraryScreenRoute
import com.vyro.feature.notifications.NotificationsRoute as NotificationsScreenRoute
import com.vyro.feature.profile.ProfileRoute as ProfileScreenRoute
import com.vyro.feature.search.SearchRoute as SearchScreenRoute
import com.vyro.feature.settings.SettingsRoute as SettingsScreenRoute
import com.vyro.feature.shorts.ShortsRoute as ShortsScreenRoute
import com.vyro.feature.subscriptions.SubscriptionsRoute as SubscriptionsScreenRoute
import com.vyro.feature.upload.UploadRoute as UploadScreenRoute
import com.vyro.feature.watch.WatchRoute as WatchScreenRoute

private data class TopLevelDestination(
    val route: Any,
    val label: String,
    val selectedIcon: ImageVector,
    val unselectedIcon: ImageVector
)

private val topLevelDestinations = listOf(
    TopLevelDestination(HomeRoute, "Home", Icons.Filled.Home, Icons.Outlined.Home),
    TopLevelDestination(ExploreRoute, "Explore", Icons.Filled.Explore, Icons.Outlined.Explore),
    TopLevelDestination(ShortsRoute, "Shorts", Icons.Outlined.PlayArrow, Icons.Outlined.PlayArrow),
    TopLevelDestination(SubscriptionsRoute, "Subs", Icons.Filled.Subscriptions, Icons.Outlined.Subscriptions),
    TopLevelDestination(LibraryRoute, "Library", Icons.Filled.VideoLibrary, Icons.Outlined.VideoLibrary)
)

@Composable
fun VyroApp(
    onPipRequest: () -> Unit = {},
    modifier: Modifier = Modifier
) {
    val navController = rememberNavController()
    val backStackEntry by navController.currentBackStackEntryAsState()
    val currentDestination = backStackEntry?.destination

    val showBottomBar = topLevelDestinations.any { dest ->
        currentDestination?.hierarchy?.any { it.hasRoute(dest.route::class) } == true
    }

    Scaffold(
        modifier = modifier.fillMaxSize(),
        containerColor = MaterialTheme.colorScheme.background,
        bottomBar = {
            if (showBottomBar) {
                Column {
                    HorizontalDivider(color = VyroThemeTokens.colors.border, thickness = 1.dp)
                    NavigationBar(
                        containerColor = MaterialTheme.colorScheme.surface,
                        tonalElevation = 0.dp
                    ) {
                        topLevelDestinations.forEach { destination ->
                            val selected = currentDestination?.hierarchy?.any {
                                it.hasRoute(destination.route::class)
                            } == true
                            NavigationBarItem(
                                selected = selected,
                                onClick = {
                                    navController.navigate(destination.route) {
                                        popUpTo(navController.graph.findStartDestination().id) { saveState = true }
                                        launchSingleTop = true
                                        restoreState = true
                                    }
                                },
                                icon = {
                                    Icon(
                                        imageVector = if (selected) destination.selectedIcon else destination.unselectedIcon,
                                        contentDescription = destination.label
                                    )
                                },
                                label = { Text(destination.label, style = MaterialTheme.typography.labelSmall, maxLines = 1) },
                                colors = NavigationBarItemDefaults.colors(
                                    selectedIconColor = MaterialTheme.colorScheme.primary,
                                    selectedTextColor = MaterialTheme.colorScheme.onBackground,
                                    indicatorColor = MaterialTheme.colorScheme.surfaceVariant,
                                    unselectedIconColor = VyroThemeTokens.colors.textSecondary,
                                    unselectedTextColor = VyroThemeTokens.colors.textSecondary
                                )
                            )
                        }
                    }
                }
            }
        }
    ) { innerPadding ->
        NavHost(
            navController = navController,
            startDestination = HomeRoute,
            modifier = Modifier.fillMaxSize().padding(innerPadding)
        ) {
            composable<HomeRoute> {
                HomeScreenRoute(
                    onSearchClick = { navController.navigate(SearchRoute) },
                    onSettingsClick = { navController.navigate(SettingsRoute) },
                    onNotificationsClick = { navController.navigate(NotificationsRoute) },
                    onUploadClick = { navController.navigate(UploadRoute) },
                    onProfileClick = { navController.navigate(ProfileRoute) },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) },
                    onChannelClick = { handle -> navController.navigate(ChannelRoute(handle)) }
                )
            }
            composable<ExploreRoute> {
                ExploreScreenRoute(
                    onSearchClick = { navController.navigate(SearchRoute) },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) }
                )
            }
            composable<ShortsRoute> { ShortsScreenRoute() }
            composable<SubscriptionsRoute> {
                SubscriptionsScreenRoute(onVideoClick = { id -> navController.navigate(WatchRoute(id)) })
            }
            composable<LibraryRoute> {
                LibraryScreenRoute(
                    onSettingsClick = { navController.navigate(SettingsRoute) },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) }
                )
            }
            composable<SearchRoute> {
                SearchScreenRoute(
                    onBackClick = { navController.popBackStack() },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) },
                    onChannelClick = { handle -> navController.navigate(ChannelRoute(handle)) }
                )
            }
            composable<SettingsRoute> {
                SettingsScreenRoute(onBackClick = { navController.popBackStack() })
            }
            composable<AuthRoute> {
                AuthScreenRoute(
                    onBackClick = { navController.popBackStack() },
                    onSuccess = { navController.popBackStack() }
                )
            }
            composable<NotificationsRoute> {
                NotificationsScreenRoute(onBackClick = { navController.popBackStack() })
            }
            composable<ProfileRoute> {
                ProfileScreenRoute(
                    onBackClick = { navController.popBackStack() },
                    onSignInClick = { navController.navigate(AuthRoute) },
                    onCreateChannelClick = { navController.navigate(CreateChannelRoute) },
                    onUploadClick = { navController.navigate(UploadRoute) },
                    onChannelClick = { handle -> navController.navigate(ChannelRoute(handle)) }
                )
            }
            composable<UploadRoute> {
                UploadScreenRoute(
                    onBackClick = { navController.popBackStack() },
                    onCreateChannelClick = { navController.navigate(CreateChannelRoute) }
                )
            }
            composable<CreateChannelRoute> {
                CreateChannelScreenRoute(
                    onBackClick = { navController.popBackStack() },
                    onCreated = { handle ->
                        navController.popBackStack()
                        navController.navigate(ChannelRoute(handle))
                    }
                )
            }
            composable<ChannelRoute> { entry ->
                val route = entry.toRoute<ChannelRoute>()
                ChannelScreenRoute(
                    handle = route.handle,
                    onBackClick = { navController.popBackStack() },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) }
                )
            }
            composable<WatchRoute> { entry ->
                val route = entry.toRoute<WatchRoute>()
                WatchScreenRoute(
                    videoId = route.videoId,
                    onBackClick = { navController.popBackStack() },
                    onChannelClick = { handle -> navController.navigate(ChannelRoute(handle)) },
                    onVideoClick = { id -> navController.navigate(WatchRoute(id)) },
                    onPipRequest = onPipRequest
                )
            }
        }
    }
}
