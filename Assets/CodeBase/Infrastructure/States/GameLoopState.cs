using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Audio;
using CodeBase.Infrastructure.Services.Balance;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.Music;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.ProgressService;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.Infrastructure.Services.WeaponMutation;
using CodeBase.Infrastructure.Map;
using CodeBase.StaticData.Weapon;
using CodeBase.Player.Movement;

namespace CodeBase.Infrastructure.States
{
    public class GameLoopState : IState
    {
        private const float HealAfterRun = 6f;

        private readonly IGameStateMachine _stateMachine;
        private readonly IProgressService _progressService;
        private readonly IGameFactory _gameFactory;
        private readonly IMapService _mapService;
        private readonly ISelectedLevelService _selectedLevel;
        private readonly IPersistentProgressService _persistentProgress;
        private readonly IAudioService _audioService;
        private readonly IMusicService _music;
        private readonly IWeaponMutationService _weaponMutations;
        private readonly IRelicService _relics;
        private readonly IBalanceService _balance;

        public GameLoopState(IGameStateMachine stateMachine, IProgressService progressService,
            IGameFactory gameFactory, IMapService mapService, ISelectedLevelService selectedLevel,
            IPersistentProgressService persistentProgress, IAudioService audioService, IMusicService musicService,
            IWeaponMutationService weaponMutations, IRelicService relics, IBalanceService balance)
        {
            _relics = relics;
            _balance = balance;
            _weaponMutations = weaponMutations;
            _stateMachine = stateMachine;
            _progressService = progressService;
            _gameFactory = gameFactory;
            _mapService = mapService;
            _selectedLevel = selectedLevel;
            _persistentProgress = persistentProgress;
            _audioService = audioService;
            _music = musicService;
        }

        public void Enter()
        {
            _music.Play(_selectedLevel.SelectedNode != null && _selectedLevel.SelectedNode.IsBoss
                ? MusicTrackId.Boss
                : MusicTrackId.Battle);
            _progressService.OnLevelUp += OnLevelUp;

            if (_gameFactory.WaveController != null)
                _gameFactory.WaveController.OnRunCompleted += OnRunCompleted;

            if (_gameFactory.PauseInputHandler != null)
                _gameFactory.PauseInputHandler.OnPausePressed += OnPausePressed;

            SetPlayerMovementEnabled(true);
        }

        public void Exit()
        {
            _progressService.OnLevelUp -= OnLevelUp;

            if (_gameFactory.WaveController != null)
                _gameFactory.WaveController.OnRunCompleted -= OnRunCompleted;

            if (_gameFactory.PauseInputHandler != null)
                _gameFactory.PauseInputHandler.OnPausePressed -= OnPausePressed;

            SetPlayerMovementEnabled(false);


            _audioService.StopLoop(AudioClipId.Walk);
            _audioService.StopLoop(AudioClipId.Run);
        }

        private void SetPlayerMovementEnabled(bool isEnabled)
        {
            if (_gameFactory.PlayerGameObject == null) return;

            if (_gameFactory.PlayerGameObject.TryGetComponent(out PlayerMovement playerMovement))
                playerMovement.enabled = isEnabled;
        }

        private void OnLevelUp(int newLevel)
        {
            _stateMachine.Enter<UpgradeState>();
        }

        private void OnRunCompleted()
        {
            // First: healing and completing the node change what the log describes.
            RunLog.Current?.FightEnded(RunOutcome.Won);

            if (_selectedLevel.SelectedNode == null)
            {
                _stateMachine.Enter<WinState>();
                return;
            }

            // Completing the node clears the selection.
            bool wasBoss = _selectedLevel.SelectedNode.IsBoss;
            bool wasElite = _selectedLevel.SelectedNode.Type == NodeType.Elite;
            
            _persistentProgress.Progress.playerState.Heal(HealAfterRun);
            RelicRules.AfterFight(_relics, _balance, _persistentProgress.Progress.playerState, wasElite);

            _mapService.CompleteSelectedNode();

            if (wasBoss || _mapService.IsMapCompleted)
            {
                _stateMachine.Enter<WinState>();
                return;
            }

            if (wasElite)
                _stateMachine.Enter<EliteRewardState, WeaponMutationStaticData>(_weaponMutations.RollEliteReward());
            else
                _stateMachine.Enter<LevelMapState>();
        }

        private void OnPausePressed()
        {
            _stateMachine.Enter<PauseState>();
        }
    }
}