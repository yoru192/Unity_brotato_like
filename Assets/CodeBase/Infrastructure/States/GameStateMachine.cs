using System;
using System.Collections.Generic;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.Event;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.HeroGrowth;
using CodeBase.Infrastructure.Services.MetaProgress;
using CodeBase.Infrastructure.Services.Music;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.SaveLoad;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.Infrastructure.Services.ShopService;
using CodeBase.Infrastructure.Services.Upgrade;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.StaticData;

namespace CodeBase.Infrastructure.States
{
    public class GameStateMachine : IGameStateMachine
    {
        private readonly Dictionary<Type, IExitableState> _states;
        private IExitableState _activeState;

        public GameStateMachine(SceneLoader sceneLoader, LoadingCurtain curtain, AllServices services,
            ICoroutineRunner coroutineRunner)
        {
            _states = new Dictionary<Type, IExitableState>
            {
                [typeof(BootstrapState)] = new BootstrapState(this, sceneLoader, services, coroutineRunner),
                [typeof(MenuState)] = new MenuState(sceneLoader, services.Single<IMusicService>()),
                [typeof(LoadoutSelectState)] = new LoadoutSelectState(sceneLoader, services.Single<IMusicService>()),
                [typeof(LevelMapState)] = new LevelMapState(this,
                    sceneLoader,
                    services.Single<IMapService>(),
                    services.Single<IMusicService>()),
                [typeof(LoadLevelState)] = new LoadLevelState(this,
                    sceneLoader,
                    curtain,
                    services.Single<IGameFactory>(),
                    services.Single<IPersistentProgressService>(),
                    services.Single<IStaticDataService>(),
                    services.Single<ISelectedLevelService>()),
                [typeof(LoadProgressState)] = new LoadProgressState(
                    this, 
                    services.Single<IPersistentProgressService>(), 
                    services.Single<ISaveLoadService>()),
                [typeof(ShopState)] = new ShopState(
                    services.Single<IShopService>(), 
                    services.Single<IGameFactory>(),
                    this,
                    services.Single<IBalanceService>(),
                    services.Single<IMapService>()),
                [typeof(UpgradeState)] = new UpgradeState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IUpgradeService>(),
                    services.Single<IBalanceService>(),
                    services.Single<IMetaProgressService>(),
                    services.Single<IHeroGrowthService>()),
                [typeof(CampfireState)] = new CampfireState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IMapService>(),
                    services.Single<IUpgradeService>(),
                    services.Single<IPersistentProgressService>(),
                    services.Single<IAudioService>(),
                    services.Single<IMetaProgressService>(),
                    services.Single<IRelicService>()),
                [typeof(TreasureState)] = new TreasureState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IStaticDataService>(),
                    services.Single<IBalanceService>(),
                    services.Single<IMapService>(),
                    services.Single<IRelicService>()),
                [typeof(AncientState)] = new AncientState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IRelicService>(),
                    services.Single<IMapService>()),
                [typeof(EventState)] = new EventState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IMapService>(),
                    services.Single<ISelectedLevelService>(),
                    services.Single<IEventService>()),
                [typeof(GameLoopState)] = new GameLoopState(this,
                    services.Single<IProgressService>(),
                    services.Single<IGameFactory>(),
                    services.Single<IMapService>(),
                    services.Single<ISelectedLevelService>(),
                    services.Single<IPersistentProgressService>(),
                    services.Single<IAudioService>(),
                    services.Single<IMusicService>(),
                    services.Single<IWeaponMutationService>(),
                    services.Single<IRelicService>(),
                    services.Single<IBalanceService>()),
                [typeof(EliteRewardState)] = new EliteRewardState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IWeaponMutationService>(),
                    services.Single<IRelicService>()),
                [typeof(GameOverState)] = new GameOverState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IShopService>(),
                    services.Single<IMetaProgressService>(),
                    services.Single<IPersistentProgressService>(),
                    services.Single<IStaticDataService>()),
                [typeof(WinState)] = new WinState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IShopService>(),
                    services.Single<IMetaProgressService>(),
                    services.Single<IPersistentProgressService>(),
                    services.Single<IStaticDataService>()),
                [typeof(PauseState)] = new PauseState(this,
                    services.Single<IGameFactory>(),
                    services.Single<IShopService>()),
            };
        }
        public void Enter<TState>() where TState : class, IState
        {
            IState state = ChangeState<TState>();
            state.Enter();
        }


        public void Enter<TState, TPayload>(TPayload payload) where TState : class, IPayloadedState<TPayload>
        {
            TState state = ChangeState<TState>();
            state.Enter(payload);
        }

        private TState ChangeState<TState>() where TState : class, IExitableState
        {
            _activeState?.Exit();
            TState state = GetState<TState>();
            _activeState = state;
            return state;
        }

        private TState GetState<TState>() where TState : class, IExitableState => 
            _states[typeof(TState)] as TState;
    }
}

