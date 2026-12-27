package com.vyro.core.database

import android.content.Context
import androidx.room.Dao
import androidx.room.Database
import androidx.room.Entity
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.PrimaryKey
import androidx.room.Query
import androidx.room.Room
import androidx.room.RoomDatabase
import dagger.Module
import dagger.Provides
import dagger.hilt.InstallIn
import dagger.hilt.android.qualifiers.ApplicationContext
import dagger.hilt.components.SingletonComponent
import kotlinx.coroutines.flow.Flow
import javax.inject.Singleton

@Entity(tableName = "cached_videos")
data class CachedVideoEntity(
    @PrimaryKey val id: String,
    val title: String,
    val channelId: String,
    val channelName: String,
    val channelHandle: String,
    val category: String = "General",
    val isShort: Boolean = false,
    val isDownloadable: Boolean = true,
    val durationSeconds: Int?,
    val thumbnailUrl: String?,
    val streamUrl: String?,
    val viewCount: Long = 0,
    val likeCount: Long = 0,
    val commentCount: Long = 0,
    val publishedAtUtc: String?,
    val cachedAtEpochMs: Long
)

@Entity(tableName = "watch_progress_cache")
data class WatchProgressEntity(
    @PrimaryKey val videoId: String,
    val positionSeconds: Int,
    val durationSeconds: Int,
    val updatedAtEpochMs: Long,
    val pendingSync: Boolean = true
)

@Entity(tableName = "search_history")
data class SearchHistoryEntity(
    @PrimaryKey val query: String,
    val searchedAtEpochMs: Long
)

@Entity(tableName = "offline_downloads")
data class OfflineDownloadEntity(
    @PrimaryKey val videoId: String,
    val title: String,
    val channelName: String,
    val localPath: String,
    val savedAtEpochMs: Long
)

@Dao
interface CachedVideoDao {
    @Query("SELECT * FROM cached_videos WHERE isShort = 0 ORDER BY cachedAtEpochMs DESC LIMIT 50")
    fun observeHomeFeed(): Flow<List<CachedVideoEntity>>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun upsertAll(videos: List<CachedVideoEntity>)

    @Query("DELETE FROM cached_videos")
    suspend fun clearAll()
}

@Dao
interface WatchProgressDao {
    @Query("SELECT * FROM watch_progress_cache WHERE pendingSync = 1")
    suspend fun getPendingSync(): List<WatchProgressEntity>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun upsert(entry: WatchProgressEntity)

    @Query("UPDATE watch_progress_cache SET pendingSync = 0 WHERE videoId = :videoId")
    suspend fun markSynced(videoId: String)
}

@Dao
interface SearchHistoryDao {
    @Query("SELECT * FROM search_history ORDER BY searchedAtEpochMs DESC LIMIT 20")
    fun observeRecent(): Flow<List<SearchHistoryEntity>>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun upsert(entry: SearchHistoryEntity)

    @Query("DELETE FROM search_history")
    suspend fun clearAll()
}

@Dao
interface OfflineDownloadDao {
    @Query("SELECT * FROM offline_downloads ORDER BY savedAtEpochMs DESC")
    fun observeAll(): Flow<List<OfflineDownloadEntity>>

    @Insert(onConflict = OnConflictStrategy.REPLACE)
    suspend fun upsert(entry: OfflineDownloadEntity)

    @Query("DELETE FROM offline_downloads WHERE videoId = :videoId")
    suspend fun delete(videoId: String)
}

@Database(
    entities = [
        CachedVideoEntity::class,
        WatchProgressEntity::class,
        SearchHistoryEntity::class,
        OfflineDownloadEntity::class
    ],
    version = 2,
    exportSchema = false
)
abstract class VyroDatabase : RoomDatabase() {
    abstract fun cachedVideoDao(): CachedVideoDao
    abstract fun watchProgressDao(): WatchProgressDao
    abstract fun searchHistoryDao(): SearchHistoryDao
    abstract fun offlineDownloadDao(): OfflineDownloadDao
}

@Module
@InstallIn(SingletonComponent::class)
object DatabaseModule {
    @Provides
    @Singleton
    fun provideDatabase(@ApplicationContext context: Context): VyroDatabase =
        Room.databaseBuilder(context, VyroDatabase::class.java, "vyro.db")
            .fallbackToDestructiveMigration()
            .build()

    @Provides fun provideCachedVideoDao(db: VyroDatabase): CachedVideoDao = db.cachedVideoDao()
    @Provides fun provideWatchProgressDao(db: VyroDatabase): WatchProgressDao = db.watchProgressDao()
    @Provides fun provideSearchHistoryDao(db: VyroDatabase): SearchHistoryDao = db.searchHistoryDao()
    @Provides fun provideOfflineDownloadDao(db: VyroDatabase): OfflineDownloadDao = db.offlineDownloadDao()
}
