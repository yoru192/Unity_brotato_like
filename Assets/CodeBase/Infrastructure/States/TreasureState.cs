using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.StaticData;
using CodeBase.StaticData.Map;

namespace CodeBase.Infrastructure.States
{
    /// <summary>A Treasure node on the map: gives its gold, completes the node and returns to the map.</summary>
    public class TreasureState : IState
    {
        private readonly IGameStateMachine _stateMachine;
        private readonly IStaticDataService _staticData;
        private readonly IBalanceService _balanceService;
        private readonly IMapService _mapService;

        public TreasureState(IGameStateMachine stateMachine, IStaticDataService staticData,
            IBalanceService balanceService, IMapService mapService)
        {
            _stateMachine = stateMachine;
            _staticData = staticData;
            _balanceService = balanceService;
            _mapService = mapService;
        }

        public void Enter()
        {
            MapStaticData settings = _staticData.GetMapSettings();
            if (settings != null)
                _balanceService.AddBalance(settings.treasureGold);

            _mapService.CompleteSelectedNode();
            _stateMachine.Enter<LevelMapState>();
        }

        public void Exit()
        {
        }
    }
}
