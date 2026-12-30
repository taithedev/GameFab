using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GameFab.Http;
using Newtonsoft.Json.Linq;

namespace GameFab
{
    // The catalog and the signed-in player's inventory.
    public sealed partial class GameFabClient
    {
        /// <summary>Gets a published item by its ID.</summary>
        public Task<CatalogItem> GetItemAsync(string itemId, CancellationToken cancellationToken = default) =>
            GetItemAsync(new JObject { ["id"] = itemId }, cancellationToken);

        /// <summary>Gets a published item by the friendly ID that the developer gave it.</summary>
        public Task<CatalogItem> GetItemByFriendlyIdAsync(
            string friendlyId, CancellationToken cancellationToken = default) =>
            GetItemAsync(
                new JObject
                {
                    ["alternateId"] = new JObject { ["type"] = "FriendlyId", ["value"] = friendlyId },
                },
                cancellationToken);

        private async Task<CatalogItem> GetItemAsync(JObject input, CancellationToken cancellationToken) =>
            (await AsPlayerAsync<CatalogItemAnswer>("Catalog/GetItem", input, Repeat.Safely, cancellationToken)).Item;

        /// <summary>Gets up to 50 published items. Those that do not exist are left out.</summary>
        public async Task<List<CatalogItem>> GetItemsAsync(
            IEnumerable<string> itemIds, CancellationToken cancellationToken = default) =>
            (await AsPlayerAsync<CatalogPage>(
                "Catalog/GetItems", new JObject { ["ids"] = new JArray(itemIds.ToArray<object>()) }, Repeat.Safely,
                cancellationToken)).Items;

        /// <summary>Finds published items that are for sale now.</summary>
        public Task<CatalogPage> SearchItemsAsync(
            SearchItemsRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var input = new JObject { ["count"] = request.Count };
            Set(input, "search", request.Search);
            Set(input, "filter", request.Filter);
            Set(input, "orderBy", request.OrderBy);
            Set(input, "continuationToken", request.ContinuationToken);
            if (request.StoreId != null) input["store"] = new JObject { ["id"] = request.StoreId };
            return AsPlayerAsync<CatalogPage>("Catalog/SearchItems", input, Repeat.Safely, cancellationToken);
        }

        /// <summary>Lists what the signed-in player has, with currencies.</summary>
        /// <param name="filter">A condition, such as <c>type eq 'currency'</c>, or null for everything.</param>
        /// <param name="count">How many stacks a page has, 1 to 100.</param>
        /// <param name="continuationToken">The token of the page before, for the next one.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<InventoryPage> GetInventoryItemsAsync(
            string filter = null, int count = 50, string continuationToken = null,
            CancellationToken cancellationToken = default)
        {
            var input = new JObject { ["count"] = count };
            Set(input, "filter", filter);
            Set(input, "continuationToken", continuationToken);
            return AsPlayerAsync<InventoryPage>(
                "Inventory/GetInventoryItems", input, Repeat.Safely, cancellationToken);
        }

        /// <summary>
        /// Buys an item or bundle with what the player has. Payment and delivery happen together or not at all.
        /// </summary>
        public Task<InventoryChange> PurchaseItemAsync(
            PurchaseRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var price = request.Price.Amounts.Select(
                one => new JObject { ["itemId"] = one.ItemId, ["amount"] = one.Amount });
            var input = new JObject
            {
                ["item"] = new JObject { ["id"] = request.ItemId },
                ["amount"] = request.Amount,
                ["priceAmounts"] = new JArray(price),
                ["idempotencyId"] = request.IdempotencyId,
            };
            Set(input, "storeId", request.StoreId);
            return AsPlayerAsync<InventoryChange>(
                "Inventory/PurchaseInventoryItems", input, Repeat.Safely, cancellationToken);
        }

        /// <summary>
        /// Uses up units of an item. For currency, the title has to allow games to spend it without buying.
        /// </summary>
        public Task<InventoryChange> SubtractItemAsync(
            SubtractRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            var item = new JObject { ["id"] = request.ItemId };
            Set(item, "stackId", request.StackId);
            var input = new JObject
            {
                ["item"] = item,
                ["amount"] = request.Amount,
                ["idempotencyId"] = request.IdempotencyId,
            };
            return AsPlayerAsync<InventoryChange>(
                "Inventory/SubtractInventoryItems", input, Repeat.Safely, cancellationToken);
        }

        /// <summary>Lists the changes to the signed-in player's inventory, newest first.</summary>
        /// <param name="count">How many changes a page has, 1 to 100.</param>
        /// <param name="continuationToken">The token of the page before, for the next one.</param>
        /// <param name="cancellationToken">Stops the call.</param>
        public Task<InventoryTransactionPage> GetTransactionHistoryAsync(
            int count = 50, string continuationToken = null, CancellationToken cancellationToken = default)
        {
            var input = new JObject { ["count"] = count, ["orderBy"] = "timestamp desc" };
            Set(input, "continuationToken", continuationToken);
            return AsPlayerAsync<InventoryTransactionPage>(
                "Inventory/GetTransactionHistory", input, Repeat.Safely, cancellationToken);
        }

        private static void Set(JObject input, string name, string value)
        {
            if (value != null) input[name] = value;
        }
    }
}
