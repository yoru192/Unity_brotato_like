using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeBase.Data;
using CodeBase.Infrastructure.Factory;
using CodeBase.Infrastructure.Services.Event;
using CodeBase.Infrastructure.Services.Map;
using CodeBase.Infrastructure.Services.RunLogging;
using CodeBase.Infrastructure.Services.SelectedLevel;
using CodeBase.StaticData.Event;
using CodeBase.UI.Screens;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CodeBase.Infrastructure.States
{
    /// <summary>An event behind a "?" node: an overlay in the map scene. The player can always leave.</summary>
    public class EventState : IState
    {
        private readonly IGameStateMachine _stateMachine;
        private readonly IGameFactory _gameFactory;
        private readonly IMapService _mapService;
        private readonly ISelectedLevelService _selectedLevel;
        private readonly IEventService _events;

        private GameObject _screenObject;
        private EventScreen _screen;
        private EventVisit _visit;

        public EventState(IGameStateMachine stateMachine, IGameFactory gameFactory, IMapService mapService,
            ISelectedLevelService selectedLevel, IEventService events)
        {
            _stateMachine = stateMachine;
            _gameFactory = gameFactory;
            _mapService = mapService;
            _selectedLevel = selectedLevel;
            _events = events;
        }

        public void Enter()
        {
            Time.timeScale = 0f;
            _ = ShowEvent();
        }

        public void Exit()
        {
            Time.timeScale = 1f;
            if (_screenObject != null)
                Object.Destroy(_screenObject);
        }

        private async Task ShowEvent()
        {
            try
            {
                _visit = _events.Open(_selectedLevel.SelectedNode);
                _screenObject = await _gameFactory.CreateEventScreen();
                _screen = _screenObject.GetComponent<EventScreen>();
                EventStaticData data = _visit.Event;
                _screen.ShowStory(data.title, data.text, data.icon, Answers(), OnAnswer);
                RunLog.Current?.ChoiceShown(ChoiceKind.Event, () => RunOptions.Event(_visit, _events));
            }
            catch (Exception e)
            {
                // Nothing was taken or given yet: a broken event must not stop the run.
                Debug.LogException(e);
                CloseToMap();
            }
        }

        private List<EventScreen.Answer> Answers()
        {
            var answers = new List<EventScreen.Answer>();
            foreach (EventOption option in _visit.Event.options)
            {
                answers.Add(new EventScreen.Answer
                {
                    Label = option.label,
                    Details = _events.Describe(_visit, option),
                    Blocked = _events.WhyBlocked(_visit, option),
                });
            }

            answers.Add(new EventScreen.Answer { Label = _visit.Event.leaveLabel });
            return answers;
        }

        private void OnAnswer(int index)
        {
            EventStaticData data = _visit.Event;
            if (index >= data.options.Count)
            {
                RunLog.Current?.ChoiceTaken(ChoiceKind.Event, index);
                CloseToMap();
                return;
            }

            EventOutcome outcome = _events.Take(_visit, data.options[index]);
            if (outcome == null) return;

            RunLog.Current?.ChoiceTaken(ChoiceKind.Event, index, outcome.GoldPaid);
            RunLog.Current?.ChoiceClosed(ChoiceKind.Event);
            _screen.ShowResult(data.title, outcome.Text, data.icon, outcome.Details, CloseToMap);
        }

        private void CloseToMap()
        {
            // First: completing the node redraws the map, which opens the next choice.
            RunLog.Current?.ChoiceClosed(ChoiceKind.Event);
            _mapService.CompleteSelectedNode();
            _stateMachine.Enter<LevelMapState>();
        }
    }
}
