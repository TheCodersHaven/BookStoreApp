using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BookStoreApp.Models;
using BookStoreApp.Data.Context;
using BookStoreApp.Data.Repositories;

namespace BookStoreApp.Business.Services
{
    /// <summary>
    /// Service for offline-first synchronization with Supabase cloud backend.
    /// Handles internet connectivity detection, batch syncing from local SyncLog,
    /// and exponential backoff retry mechanism for failed syncs.
    /// </summary>
    public class SyncService
    {
        private readonly LocalDbContext _context;
        private readonly OrderRepository _orderRepository;
        private readonly ProductRepository _productRepository;
        private readonly UserRepository _userRepository;
        private readonly HttpClient _httpClient;
        
        // Supabase configuration (would typically come from appsettings or environment)
        private readonly string _supabaseUrl;
        private readonly string _supabaseKey;
        
        // Retry configuration
        private const int MaxRetries = 5;
        private const int InitialDelayMs = 1000; // 1 second
        private const double BackoffMultiplier = 2.0;
        
        private ServiceSyncStatus _syncStatus = ServiceSyncStatus.Idle;

        public SyncService(
            LocalDbContext context,
            OrderRepository orderRepository,
            ProductRepository productRepository,
            UserRepository userRepository,
            string supabaseUrl,
            string supabaseKey)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));
            _productRepository = productRepository ?? throw new ArgumentNullException(nameof(productRepository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _supabaseUrl = supabaseUrl ?? throw new ArgumentNullException(nameof(supabaseUrl));
            _supabaseKey = supabaseKey ?? throw new ArgumentNullException(nameof(supabaseKey));
            
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("apikey", _supabaseKey);
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_supabaseKey}");
        }

        /// <summary>
        /// Gets the current sync status
        /// </summary>
        public ServiceSyncStatus GetSyncStatus() => _syncStatus;

        /// <summary>
        /// Checks if internet connectivity is available
        /// </summary>
        public bool IsInternetAvailable()
        {
            try
            {
                using (var ping = new Ping())
                {
                    // Try pinging common DNS servers
                    var result = ping.Send("8.8.8.8", timeout: 3000);
                    return result?.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to sync pending changes with Supabase.
        /// Uses exponential backoff for retries on network failures.
        /// </summary>
        public async Task<SyncResult> SyncAsync()
        {
            _syncStatus = ServiceSyncStatus.Syncing;
            var result = new SyncResult();

            try
            {
                // Check internet connectivity first
                if (!IsInternetAvailable())
                {
                    _syncStatus = ServiceSyncStatus.OfflineMode;
                    result.Success = false;
                    result.Message = "No internet connectivity detected. Changes saved locally.";
                    result.SyncItemCount = 0;
                    return result;
                }

                // Get pending sync items from SyncLog
                var pendingSyncItems = GetPendingSyncItems();
                result.SyncItemCount = pendingSyncItems.Count;

                if (pendingSyncItems.Count == 0)
                {
                    _syncStatus = ServiceSyncStatus.Synced;
                    result.Success = true;
                    result.Message = "No pending items to sync.";
                    return result;
                }

                // Attempt to sync with exponential backoff
                result.Success = await SyncWithRetryAsync(pendingSyncItems);

                if (result.Success)
                {
                    _syncStatus = ServiceSyncStatus.Synced;
                    result.Message = $"Successfully synced {pendingSyncItems.Count} items to Supabase.";
                    MarkSyncItemsAssynced(pendingSyncItems);
                }
                else
                {
                    _syncStatus = ServiceSyncStatus.SyncFailed;
                    result.Message = $"Failed to sync after {MaxRetries} attempts. Items saved for retry.";
                }

                return result;
            }
            catch (Exception ex)
            {
                _syncStatus = ServiceSyncStatus.SyncFailed;
                result.Success = false;
                result.Message = $"Sync error: {ex.Message}";
                result.SyncItemCount = 0;
                return result;
            }
        }

        /// <summary>
        /// Syncs with exponential backoff retry logic
        /// </summary>
        private async Task<bool> SyncWithRetryAsync(List<SyncLog> pendingItems)
        {
            int delayMs = InitialDelayMs;

            for (int attempt = 0; attempt < MaxRetries; attempt++)
            {
                try
                {
                    // Prepare batch sync payload
                    var syncPayload = PrepareSyncPayload(pendingItems);

                    // Send to Supabase
                    var response = await SendSyncBatchAsync(syncPayload);

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                    // If not success and not last attempt, wait and retry
                    if (attempt < MaxRetries - 1)
                    {
                        await Task.Delay(delayMs);
                        delayMs = (int)(delayMs * BackoffMultiplier);
                    }
                }
                catch (HttpRequestException)
                {
                    // Network error, will retry
                    if (attempt < MaxRetries - 1)
                    {
                        await Task.Delay(delayMs);
                        delayMs = (int)(delayMs * BackoffMultiplier);
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Retrieves pending sync items from the SyncLog table
        /// </summary>
        private List<SyncLog> GetPendingSyncItems()
        {
            const string sql = @"
                SELECT Id, TableName, RecordId, Action, Status, RetryCount, LastAttempt, ErrorMessage, CreatedAt
                FROM SyncLog
                WHERE Status = 1
                ORDER BY CreatedAt ASC
                LIMIT 1000"; // Batch limit to avoid overwhelming the server

            var syncItems = new List<SyncLog>();
            using (var reader = _context.ExecuteReader(sql, System.Array.Empty<Microsoft.Data.Sqlite.SqliteParameter>()))
            {
                while (reader.Read())
                {
                    syncItems.Add(new SyncLog
                    {
                        Id = reader.GetInt32(0),
                        TableName = reader.GetString(1),
                        RecordId = reader.GetInt32(2),
                        Action = reader.GetString(3),
                        Status = (SyncStatus)reader.GetInt32(4),
                        RetryCount = reader.GetInt32(5),
                        LastAttempt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                        ErrorMessage = reader.IsDBNull(7) ? null : reader.GetString(7),
                        CreatedAt = reader.GetDateTime(8)
                    });
                }
            }

            return syncItems;
        }

        /// <summary>
        /// Marks sync items as synced in the local database
        /// </summary>
        private void MarkSyncItemsAssynced(List<SyncLog> syncItems)
        {
            const string sql = "UPDATE SyncLog SET Status = 2 WHERE Id = @Id";

            foreach (var item in syncItems)
            {
                var parameters = new[] { new Microsoft.Data.Sqlite.SqliteParameter("@Id", item.Id) };
                _context.ExecuteNonQuery(sql, parameters);
            }
        }

        /// <summary>
        /// Prepares the sync payload for batch transmission to Supabase
        /// </summary>
        private object PrepareSyncPayload(List<SyncLog> pendingItems)
        {
            var payload = new
            {
                timestamp = DateTime.UtcNow,
                items = pendingItems.Select(item => new
                {
                    tableName = item.TableName,
                    recordId = item.RecordId,
                    action = item.Action,
                    createdAt = item.CreatedAt,
                    data = GetEntityData(item)
                }).ToList()
            };

            return payload;
        }

        /// <summary>
        /// Retrieves the actual entity data for a sync log item
        /// </summary>
        private object? GetEntityData(SyncLog syncLog)
        {
            return syncLog.TableName.ToLower() switch
            {
                "orders" => _orderRepository.GetById(syncLog.RecordId),
                "products" => _productRepository.GetById(syncLog.RecordId),
                "users" => _userRepository.GetById(syncLog.RecordId),
                _ => null
            };
        }

        /// <summary>
        /// Sends the sync batch to Supabase
        /// </summary>
        private async Task<HttpResponseMessage> SendSyncBatchAsync(object payload)
        {
            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var endpoint = $"{_supabaseUrl}/rest/v1/rpc/sync_batch";
            return await _httpClient.PostAsync(endpoint, content);
        }
    }

    /// <summary>
    /// Represents the status of the sync service
    /// </summary>
    public enum ServiceSyncStatus
    {
        Idle,
        Syncing,
        Synced,
        SyncFailed,
        OfflineMode
    }

    /// <summary>
    /// Result of a sync operation
    /// </summary>
    public class SyncResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int SyncItemCount { get; set; }
        public DateTime SyncTime { get; set; } = DateTime.Now;
    }
}

