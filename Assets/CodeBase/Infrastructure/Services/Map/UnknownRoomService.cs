using CodeBase.Data;
using CodeBase.Infrastructure.Map;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;
using CodeBase.StaticData.Relic;
using UnityEngine;

namespace CodeBase.Infrastructure.Services.Map
{
    public class UnknownRoomService : IUnknownRoomService
    {
        private readonly IStaticDataService _staticData;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IRelicService _relics;
        private readonly IBalanceService _balance;

        public UnknownRoomService(IStaticDataService staticData, IPersistentProgressService persistentProgress,
            IRelicService relics, IBalanceService balance)
        {
            _relics = relics;
            _balance = balance;
            _staticData = staticData;
            _persistentProgress = persistentProgress;
        }

        public NodeType Open(MapNode node)
        {
            MapProgress progress = _persistentProgress.Progress.mapProgress;
            foreach (OpenedRoom room in progress.openedRooms)
            {
                if (room.nodeId == node.Id)
                    return room.type;
            }

            NodeType type = Roll(node, progress);
            progress.openedRooms.Add(new OpenedRoom { nodeId = node.Id, type = type });
            progress.unknownWithoutFight = type == NodeType.Combat ? 0 : progress.unknownWithoutFight + 1;
            progress.unknownWithoutShop = type == NodeType.Shop ? 0 : progress.unknownWithoutShop + 1;
            progress.unknownWithoutTreasure = type == NodeType.Treasure ? 0 : progress.unknownWithoutTreasure + 1;

            if (_relics.Has(RelicId.TatteredMap))
                _balance.AddBalance(Mathf.RoundToInt(_relics.GetValue(RelicId.TatteredMap)));
            return type;
        }

        private NodeType Roll(MapNode node, MapProgress progress)
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings == null) return NodeType.Combat;

            // Other primes than in MapLevelLibrary and LoadLevelState, so the rolls of one node do not correlate.
            double roll = new System.Random(unchecked(progress.seed * 39916801 ^ node.Id * 86028121)).NextDouble();

            if (!_relics.Has(RelicId.PilgrimsCompass))
                roll -= settings.unknownFightChance * (progress.unknownWithoutFight + 1);
            if (roll < 0) return NodeType.Combat;

            roll -= settings.unknownTreasureChance * (progress.unknownWithoutTreasure + 1);
            if (roll < 0) return NodeType.Treasure;

            roll -= settings.unknownShopChance * (progress.unknownWithoutShop + 1);
            return roll < 0 ? NodeType.Shop : NodeType.Event;
        }
    }
}
