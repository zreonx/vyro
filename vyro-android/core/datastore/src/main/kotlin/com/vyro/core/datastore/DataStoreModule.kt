package com.vyro.core.datastore

import dagger.Binds
import dagger.Module
import dagger.hilt.InstallIn
import dagger.hilt.components.SingletonComponent
import javax.inject.Singleton

@Module
@InstallIn(SingletonComponent::class)
abstract class DataStoreModule {
    @Binds
    @Singleton
    abstract fun bindUserPreferences(impl: UserPreferencesDataStore): UserPreferencesRepository

    @Binds
    @Singleton
    abstract fun bindSecureTokenStore(impl: KeystoreSecureTokenStore): SecureTokenStore
}
