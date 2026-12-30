using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Scripting;

namespace GameFab
{
    /// <summary>A published item, currency, bundle or store of the catalog.</summary>
    [Preserve]
    public sealed class CatalogItem
    {
        [Preserve, JsonConstructor]
        internal CatalogItem()
        {
        }

        /// <summary>The item's ID.</summary>
        [Preserve, JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        /// <summary><c>catalogItem</c>, <c>currency</c>, <c>bundle</c>, <c>store</c> or <c>subscription</c>.</summary>
        [Preserve, JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        /// <summary>The name by language. See <see cref="GetTitle"/>.</summary>
        [Preserve, JsonProperty("title", Required = Required.Always)]
        public Dictionary<string, string> Title { get; private set; }

        /// <summary>The description by language, or null.</summary>
        [Preserve, JsonProperty("description")]
        public Dictionary<string, string> Description { get; private set; }

        /// <summary>Other IDs, such as the friendly one, or null.</summary>
        [Preserve, JsonProperty("alternateIds")]
        public List<CatalogAlternateId> AlternateIds { get; private set; }

        /// <summary>The content type that the developer gave it, or null.</summary>
        [Preserve, JsonProperty("contentType")]
        public string ContentType { get; private set; }

        /// <summary>The tags, or null.</summary>
        [Preserve, JsonProperty("tags")]
        public List<string> Tags { get; private set; }

        /// <summary>The pictures, or null.</summary>
        [Preserve, JsonProperty("images")]
        public List<CatalogImage> Images { get; private set; }

        /// <summary>The developer's own JSON, or null.</summary>
        [Preserve, JsonProperty("displayProperties")]
        public JObject DisplayProperties { get; private set; }

        /// <summary>What a bundle contains or a store sells, or null.</summary>
        [Preserve, JsonProperty("itemReferences")]
        public List<CatalogItemReference> ItemReferences { get; private set; }

        /// <summary>What it costs, or null when it is not sold by itself.</summary>
        [Preserve, JsonProperty("priceOptions")]
        public CatalogPriceOptions PriceOptions { get; private set; }

        /// <summary>It is not for sale before this.</summary>
        [Preserve, JsonProperty("startDate")]
        public DateTimeOffset? StartDate { get; private set; }

        /// <summary>It is not for sale from this moment on.</summary>
        [Preserve, JsonProperty("endDate")]
        public DateTimeOffset? EndDate { get; private set; }

        /// <summary>The name in a language such as <c>pt-BR</c>, or the neutral one when there is none.</summary>
        public string GetTitle(string language = null) => InLanguage(Title, language);

        /// <summary>The description in a language, or the neutral one, or null.</summary>
        public string GetDescription(string language = null) => InLanguage(Description, language);

        private static string InLanguage(Dictionary<string, string> texts, string language)
        {
            if (texts == null) return null;
            if (language != null && texts.TryGetValue(language, out var text)) return text;
            return texts.TryGetValue("NEUTRAL", out var neutral) ? neutral : null;
        }
    }

    /// <summary>Another ID of an item.</summary>
    [Preserve]
    public sealed class CatalogAlternateId
    {
        [Preserve, JsonConstructor]
        internal CatalogAlternateId()
        {
        }

        /// <summary><c>FriendlyId</c>, or the name of a marketplace.</summary>
        [Preserve, JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        /// <summary>The ID.</summary>
        [Preserve, JsonProperty("value", Required = Required.Always)]
        public string Value { get; private set; }
    }

    /// <summary>A picture of an item.</summary>
    [Preserve]
    public sealed class CatalogImage
    {
        [Preserve, JsonConstructor]
        internal CatalogImage()
        {
        }

        /// <summary><c>thumbnail</c> or <c>screenshot</c>.</summary>
        [Preserve, JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        /// <summary>The HTTPS address.</summary>
        [Preserve, JsonProperty("url", Required = Required.Always)]
        public string Url { get; private set; }

        /// <summary>The developer's label, or null.</summary>
        [Preserve, JsonProperty("tag")]
        public string Tag { get; private set; }
    }

    /// <summary>An item in a bundle or store.</summary>
    [Preserve]
    public sealed class CatalogItemReference
    {
        [Preserve, JsonConstructor]
        internal CatalogItemReference()
        {
        }

        /// <summary>The item's ID.</summary>
        [Preserve, JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        /// <summary>How many units.</summary>
        [Preserve, JsonProperty("amount")]
        public int? Amount { get; private set; }

        /// <summary>The price in this store, or null when it is the item's own.</summary>
        [Preserve, JsonProperty("priceOptions")]
        public CatalogPriceOptions PriceOptions { get; private set; }
    }

    /// <summary>The prices of an item. The buyer chooses one.</summary>
    [Preserve]
    public sealed class CatalogPriceOptions
    {
        [Preserve, JsonConstructor]
        internal CatalogPriceOptions()
        {
        }

        /// <summary>The prices.</summary>
        [Preserve, JsonProperty("prices", Required = Required.Always)]
        public List<CatalogPrice> Prices { get; private set; }
    }

    /// <summary>One price. All its amounts are paid together.</summary>
    [Preserve]
    public sealed class CatalogPrice
    {
        [Preserve, JsonConstructor]
        internal CatalogPrice()
        {
        }

        /// <summary>What is paid. Empty means free.</summary>
        [Preserve, JsonProperty("amounts", Required = Required.Always)]
        public List<CatalogPriceAmount> Amounts { get; private set; }

        /// <summary>How many units this buys. Null means 1.</summary>
        [Preserve, JsonProperty("unitAmount")]
        public int? UnitAmount { get; private set; }

        /// <summary>How long this buys, or null.</summary>
        [Preserve, JsonProperty("unitDurationInSeconds")]
        public int? UnitDurationInSeconds { get; private set; }
    }

    /// <summary>An amount of one currency or item.</summary>
    [Preserve]
    public sealed class CatalogPriceAmount
    {
        [Preserve, JsonConstructor]
        internal CatalogPriceAmount()
        {
        }

        /// <summary>The ID of the currency or item.</summary>
        [Preserve, JsonProperty("itemId", Required = Required.Always)]
        public string ItemId { get; private set; }

        /// <summary>How many units.</summary>
        [Preserve, JsonProperty("amount", Required = Required.Always)]
        public int Amount { get; private set; }
    }

    /// <summary>One page of catalog items.</summary>
    [Preserve]
    public sealed class CatalogPage
    {
        [Preserve, JsonConstructor]
        internal CatalogPage()
        {
        }

        /// <summary>The items.</summary>
        [Preserve, JsonProperty("items", Required = Required.Always)]
        public List<CatalogItem> Items { get; private set; }

        /// <summary>Pass it to get the next page. Null on the last one.</summary>
        [Preserve, JsonProperty("continuationToken")]
        public string ContinuationToken { get; private set; }
    }

    /// <summary>What GetItem answers.</summary>
    [Preserve]
    internal sealed class CatalogItemAnswer
    {
        [Preserve, JsonConstructor]
        internal CatalogItemAnswer()
        {
        }

        [Preserve, JsonProperty("item", Required = Required.Always)]
        internal CatalogItem Item { get; private set; }
    }

    /// <summary>A stack of an item or currency that the player has.</summary>
    [Preserve]
    public sealed class InventoryItem
    {
        [Preserve, JsonConstructor]
        internal InventoryItem()
        {
        }

        /// <summary>The item's ID in the catalog.</summary>
        [Preserve, JsonProperty("id", Required = Required.Always)]
        public string Id { get; private set; }

        /// <summary>The stack's ID. Most items have one stack, <c>default</c>.</summary>
        [Preserve, JsonProperty("stackId", Required = Required.Always)]
        public string StackId { get; private set; }

        /// <summary>The item's type, such as <c>currency</c>.</summary>
        [Preserve, JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        /// <summary>How many units.</summary>
        [Preserve, JsonProperty("amount", Required = Required.Always)]
        public int Amount { get; private set; }

        /// <summary>JSON that belongs to this stack, or null.</summary>
        [Preserve, JsonProperty("displayProperties")]
        public JObject DisplayProperties { get; private set; }

        /// <summary>When the stack disappears, or null.</summary>
        [Preserve, JsonProperty("expirationDate")]
        public DateTimeOffset? ExpirationDate { get; private set; }

        /// <summary>When a currency that comes back grows next, or null.</summary>
        [Preserve, JsonProperty("nextRegenerationDate")]
        public DateTimeOffset? NextRegenerationDate { get; private set; }
    }

    /// <summary>One page of an inventory.</summary>
    [Preserve]
    public sealed class InventoryPage
    {
        [Preserve, JsonConstructor]
        internal InventoryPage()
        {
        }

        /// <summary>The stacks.</summary>
        [Preserve, JsonProperty("items", Required = Required.Always)]
        public List<InventoryItem> Items { get; private set; }

        /// <summary>Pass it to get the next page. Null on the last one.</summary>
        [Preserve, JsonProperty("continuationToken")]
        public string ContinuationToken { get; private set; }
    }

    /// <summary>A change to an inventory that was made.</summary>
    [Preserve]
    public sealed class InventoryChange
    {
        [Preserve, JsonConstructor]
        internal InventoryChange()
        {
        }

        /// <summary>The IDs of the change in the transaction history.</summary>
        [Preserve, JsonProperty("transactionIds", Required = Required.Always)]
        public List<string> TransactionIds { get; private set; }
    }

    /// <summary>A change to an inventory, from its history.</summary>
    [Preserve]
    public sealed class InventoryTransaction
    {
        [Preserve, JsonConstructor]
        internal InventoryTransaction()
        {
        }

        /// <summary>The change's ID.</summary>
        [Preserve, JsonProperty("transactionId", Required = Required.Always)]
        public string TransactionId { get; private set; }

        /// <summary>When it happened.</summary>
        [Preserve, JsonProperty("timestamp", Required = Required.Always)]
        public DateTimeOffset Timestamp { get; private set; }

        /// <summary>Such as <c>Purchase</c>, <c>Add</c> or <c>Subtract</c>.</summary>
        [Preserve, JsonProperty("operationType", Required = Required.Always)]
        public string OperationType { get; private set; }

        /// <summary><c>player</c>, <c>title_key</c>, <c>developer</c> or <c>system</c>.</summary>
        [Preserve, JsonProperty("madeBy", Required = Required.Always)]
        public string MadeBy { get; private set; }

        /// <summary>What came and went.</summary>
        [Preserve, JsonProperty("operations", Required = Required.Always)]
        public List<InventoryTransactionOperation> Operations { get; private set; }
    }

    /// <summary>One part of a change.</summary>
    [Preserve]
    public sealed class InventoryTransactionOperation
    {
        [Preserve, JsonConstructor]
        internal InventoryTransactionOperation()
        {
        }

        /// <summary><c>Add</c>, <c>Subtract</c>, <c>Update</c> or <c>Delete</c>.</summary>
        [Preserve, JsonProperty("type", Required = Required.Always)]
        public string Type { get; private set; }

        /// <summary>The item's ID.</summary>
        [Preserve, JsonProperty("itemId", Required = Required.Always)]
        public string ItemId { get; private set; }

        /// <summary>The stack's ID.</summary>
        [Preserve, JsonProperty("stackId", Required = Required.Always)]
        public string StackId { get; private set; }

        /// <summary>How many units came or went.</summary>
        [Preserve, JsonProperty("amount", Required = Required.Always)]
        public int Amount { get; private set; }

        /// <summary>What the stack held afterwards.</summary>
        [Preserve, JsonProperty("balance", Required = Required.Always)]
        public int Balance { get; private set; }
    }

    /// <summary>One page of the transaction history.</summary>
    [Preserve]
    public sealed class InventoryTransactionPage
    {
        [Preserve, JsonConstructor]
        internal InventoryTransactionPage()
        {
        }

        /// <summary>The changes.</summary>
        [Preserve, JsonProperty("transactions", Required = Required.Always)]
        public List<InventoryTransaction> Transactions { get; private set; }

        /// <summary>Pass it to get the next page. Null on the last one.</summary>
        [Preserve, JsonProperty("continuationToken")]
        public string ContinuationToken { get; private set; }
    }
}
