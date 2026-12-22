using System;
using System.Collections.Generic;
using System.Linq;
using YargTourMode.Domain.Core;

namespace YargTourMode.Domain.Pedals
{
    public enum PurchaseResult
    {
        Success = 0,
        NotFound = 1,
        AlreadyPurchased = 2,
        NotEnoughCash = 3,
        SlotsFull = 4,
        AlreadyOwned = 5
    }

    /// <summary>
    /// Generates weighted shop offers and manages buying, selling, and rerolling pedals.
    /// </summary>
    public static class PedalShopService
    {
        public const int DefaultOfferCount = 4;

        public static List<ShopOfferEntry> GenerateOffers(TourRunState state, Random rng, int count = DefaultOfferCount)
        {
            rng ??= new Random();
            var ownedAll = new HashSet<string>(state.OwnedPassives, StringComparer.Ordinal);
            foreach (var c in state.OwnedConsumables)
                ownedAll.Add(c);

            var candidates = PedalRegistry.All
                .Where(p => !ownedAll.Contains(p.Id))
                .ToList();

            var offers = new List<ShopOfferEntry>(count);
            while (offers.Count < count && candidates.Count > 0)
            {
                var picked = PickWeighted(candidates, state.CurrentSetIndex, offers.Count, rng);
                candidates.Remove(picked);
                int originalCost = StarEconomyService.GetPedalBuyCost(picked);
                offers.Add(new ShopOfferEntry
                {
                    PedalId = picked.Id,
                    OriginalCostCash = originalCost,
                    CostCash = originalCost,
                    IsOnSale = false,
                    Purchased = false
                });
            }

            if (offers.Count > 0)
            {
                int saleIdx = rng.Next(offers.Count);
                offers[saleIdx].IsOnSale = true;
                offers[saleIdx].CostCash = StarEconomyService.ApplySaleDiscount(offers[saleIdx].OriginalCostCash);
            }

            return offers;
        }

        public static PurchaseResult TryBuyOffer(TourRunState state, int offerIndex, int? replaceSlotIndex = null)
        {
            if (state == null || offerIndex < 0 || offerIndex >= state.CurrentShopOffers.Count)
                return PurchaseResult.NotFound;

            var offer = state.CurrentShopOffers[offerIndex];
            if (offer.Purchased)
                return PurchaseResult.AlreadyPurchased;

            var def = PedalRegistry.GetById(offer.PedalId);
            if (def == null)
                return PurchaseResult.NotFound;

            if (state.Cash < offer.CostCash)
                return PurchaseResult.NotEnoughCash;

            var targetList = def.Kind == PedalKind.Passive ? state.OwnedPassives : state.OwnedConsumables;
            int maxSlots = def.Kind == PedalKind.Passive ? state.MaxPassiveSlots : state.MaxConsumableSlots;

            if (targetList.Contains(def.Id))
                return PurchaseResult.AlreadyOwned;

            if (targetList.Count >= maxSlots)
            {
                if (!replaceSlotIndex.HasValue || replaceSlotIndex.Value < 0 || replaceSlotIndex.Value >= targetList.Count)
                    return PurchaseResult.SlotsFull;

                string replacedId = targetList[replaceSlotIndex.Value];
                var replacedDef = PedalRegistry.GetById(replacedId);
                if (replacedDef != null)
                    state.Cash += StarEconomyService.GetPedalSellValue(replacedDef);

                state.ArmedConsumables.Remove(replacedId);
                targetList[replaceSlotIndex.Value] = def.Id;
            }
            else
            {
                targetList.Add(def.Id);
            }

            state.Cash -= offer.CostCash;
            offer.Purchased = true;
            return PurchaseResult.Success;
        }

        public static bool TrySellOwned(TourRunState state, PedalKind kind, int slotIndex)
        {
            if (state == null) return false;
            var list = kind == PedalKind.Passive ? state.OwnedPassives : state.OwnedConsumables;
            if (slotIndex < 0 || slotIndex >= list.Count)
                return false;

            string id = list[slotIndex];
            var def = PedalRegistry.GetById(id);
            if (def != null)
                state.Cash += StarEconomyService.GetPedalSellValue(def);

            state.ArmedConsumables.Remove(id);
            list.RemoveAt(slotIndex);
            return true;
        }

        public static bool TryReroll(TourRunState state, Random rng, int baseRerollCost, int offerCount = DefaultOfferCount)
        {
            if (state == null) return false;
            bool hasRecordLabel = state.OwnedPassives.Contains(PedalIds.RecordLabelDeal);
            int cost = StarEconomyService.GetRerollCost(baseRerollCost, state.ShopRerollCount, hasRecordLabel);
            if (state.Cash < cost)
                return false;

            state.Cash -= cost;
            state.ShopRerollCount++;
            state.CurrentShopOffers = GenerateOffers(state, rng, offerCount);
            return true;
        }

        private static PedalDefinition PickWeighted(List<PedalDefinition> pool, int setIndex, int slotIdx, Random rng)
        {
            // Guarantee at least one consumable option if available when generating the last slot
            if (slotIdx == DefaultOfferCount - 1)
            {
                var consumables = pool.Where(p => p.Kind == PedalKind.Consumable).ToList();
                if (consumables.Count > 0 && rng.NextDouble() < 0.45)
                    return consumables[rng.Next(consumables.Count)];
            }

            double totalWeight = 0;
            var weights = new double[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                double w = GetWeight(pool[i], setIndex);
                weights[i] = w;
                totalWeight += w;
            }

            double roll = rng.NextDouble() * totalWeight;
            double acc = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += weights[i];
                if (roll <= acc)
                    return pool[i];
            }

            return pool[pool.Count - 1];
        }

        private static double GetWeight(PedalDefinition def, int setIndex)
        {
            if (def.Kind == PedalKind.Consumable)
                return 2.5;

            return (def.Rarity, setIndex) switch
            {
                (PedalRarity.Common, 0) => 6.0,
                (PedalRarity.Common, 1) => 4.5,
                (PedalRarity.Common, _) => 3.0,

                (PedalRarity.Rare, 0) => 2.5,
                (PedalRarity.Rare, 1) => 4.0,
                (PedalRarity.Rare, _) => 4.5,

                (PedalRarity.Epic, 0) => 0.8,
                (PedalRarity.Epic, 1) => 1.8,
                (PedalRarity.Epic, 2) => 3.0,
                (PedalRarity.Epic, _) => 4.0,
                _ => 1.0
            };
        }
    }
}
