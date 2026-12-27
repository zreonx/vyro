package com.vyro.core.navigation

import kotlinx.serialization.Serializable

@Serializable data object HomeRoute
@Serializable data object ExploreRoute
@Serializable data object ShortsRoute
@Serializable data object SubscriptionsRoute
@Serializable data object LibraryRoute
@Serializable data object SearchRoute
@Serializable data object SettingsRoute
@Serializable data object AuthRoute
@Serializable data object NotificationsRoute
@Serializable data object ProfileRoute
@Serializable data object UploadRoute
@Serializable data object CreateChannelRoute
@Serializable data class WatchRoute(val videoId: String)
@Serializable data class ChannelRoute(val handle: String)
@Serializable data class PlaylistDetailRoute(val playlistId: String, val title: String)
