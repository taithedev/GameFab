using System;

namespace GameFab
{
    /// <summary>Which catalog items to find. Leave a field null when it does not matter.</summary>
    public sealed class SearchItemsRequest
    {
        /// <summary>Words to look for.</summary>
        public string Search { get; set; }
        /// <summary>
        /// A condition, such as <c>type eq 'catalogItem' and tags/any(t: t eq 'hat')</c>.
        /// </summary>
        public string Filter { get; set; }
        /// <summary><c>title</c>, <c>creationDate</c>, <c>lastModifiedDate</c> or <c>startDate</c>, then <c>asc</c> or <c>desc</c>.</summary>
        public string OrderBy { get; set; }
        /// <summary>Only what this store sells.</summary>
        public string StoreId { get; set; }
        /// <summary>How many items a page has, 1 to 100.</summary>
        public int Count { get; set; } = 10;
        /// <summary>The token of the page before, for the next one.</summary>
        public string ContinuationToken { get; set; }
    }

    /// <summary>
    /// A purchase with what the player owns. Make one for each time the player decides to buy. If the call fails
    /// without a clear answer, send the same object again: it is never paid twice.
    /// </summary>
    public sealed class PurchaseRequest
    {
        /// <summary>Creates a purchase.</summary>
        /// <param name="itemId">The item or bundle to buy.</param>
        /// <param name="price">The price that the player agreed to, from the item or the store.</param>
        public PurchaseRequest(string itemId, CatalogPrice price)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            Price = price ?? throw new ArgumentNullException(nameof(price));
            Amount = price.UnitAmount ?? 1;
        }

        /// <summary>The item or bundle to buy.</summary>
        public string ItemId { get; }
        /// <summary>The price that the player agreed to. If it has changed, the call fails with WrongPrice.</summary>
        public CatalogPrice Price { get; }
        /// <summary>How many units to buy. A multiple of the price's units.</summary>
        public int Amount { get; set; }
        /// <summary>The store that the price is from, or null for the item's own price.</summary>
        public string StoreId { get; set; }
        /// <summary>The ID by which the service recognises this purchase when it is sent again.</summary>
        public string IdempotencyId { get; set; } = Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// Using up items or currency. Make one for each use. If the call fails without a clear answer, send the same
    /// object again: nothing is taken twice.
    /// </summary>
    public sealed class SubtractRequest
    {
        /// <summary>Creates a request.</summary>
        /// <param name="itemId">The item or currency.</param>
        /// <param name="amount">How many units to take.</param>
        public SubtractRequest(string itemId, int amount = 1)
        {
            ItemId = itemId ?? throw new ArgumentNullException(nameof(itemId));
            Amount = amount;
        }

        /// <summary>The item or currency.</summary>
        public string ItemId { get; }
        /// <summary>How many units to take.</summary>
        public int Amount { get; }
        /// <summary>The stack to take from, or null for the item's usual one.</summary>
        public string StackId { get; set; }
        /// <summary>The ID by which the service recognises this use when it is sent again.</summary>
        public string IdempotencyId { get; set; } = Guid.NewGuid().ToString("N");
    }
}
