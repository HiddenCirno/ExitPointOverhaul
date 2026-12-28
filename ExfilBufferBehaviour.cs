using EFT;
using EFT.Communications;
using EFT.Interactive;
using EFT.UI;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExfilImprovements
{
    public class ExfilBufferBehaviour : MonoBehaviour
    {
        public class BufferedEntry
        {
            public Player Player;
            public ExfiltrationPoint Point;
            public Action<bool> Callback;
        }

        public static readonly Dictionary<int, BufferedEntry> Buffering = new Dictionary<int, BufferedEntry>();
        public static readonly Dictionary<int, BufferedEntry> Opening = new Dictionary<int, BufferedEntry>();
        public static readonly Dictionary<int, BufferedEntry> BufferedDone = new Dictionary<int, BufferedEntry>();

        private static AvailableInteractionState _interactionState;
        private static readonly Action _startCountdownAction = StartCountdown;

        public static bool IsBufferCountdownShown;

        public ExfilBufferBehaviour(IntPtr ptr) : base(ptr) { }

        public static AvailableInteractionState GetInteractionState()
        {
            if (_interactionState == null)
            {
                _interactionState = new AvailableInteractionState();
                InteractionAction action = new InteractionAction
                {
                    Name = "Transit/Interaction",
                    Action = (Il2CppSystem.Action)_startCountdownAction
                };
                _interactionState.Actions.Add(action);
                _interactionState.SelectedAction = action;
            }
            return _interactionState;
        }

        public static void StartCountdown()
        {
            try
            {
                Player my = GamePlayerOwner.MyPlayer;
                if (my == null) return;

                if (!Buffering.TryGetValue(my.Id, out BufferedEntry entry))
                    return;

                if (my.CurrentState == null || my.CurrentState.TryCast<IdlePlayerState>() == null)
                {
                    NotificationManager.DisplayMessageNotification(
                        "NeedIdle".Localized(null),
                        ENotificationDurationType.Default,
                        ENotificationIconType.Default,
                        null,
                        false);
                    return;
                }

                Buffering.Remove(my.Id);
                Opening[my.Id] = entry;

                GameUI ui = MonoBehaviourSingleton<GameUI>.Instance;
                if (ui != null)
                {
                    IsBufferCountdownShown = true;
                    ui.LocationTransitTimerPanel.Show(Plugin.BufferSeconds.Value, "Confirmation {0:F1}");
                }

                Action<bool> callback = successful => OnBufferFinished(entry, successful);
                entry.Callback = callback;
                my.CurrentManagedState.Plant(true, true, Plugin.BufferSeconds.Value,
                    (Il2CppSystem.Action<bool>)callback);
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] 开始缓冲倒计时失败: {ex}");
            }
        }

        public static void OnBufferFinished(BufferedEntry entry, bool successful)
        {
            try
            {
                GameUI ui = MonoBehaviourSingleton<GameUI>.Instance;
                if (ui != null)
                {
                    ui.LocationTransitTimerPanel.Close();
                }
                Patches.ExfilUnlockPatch.LocationTransitGreenPatch.RestoreColors();
                if (entry == null || entry.Player == null || entry.Point == null)
                    return;

                int id = entry.Player.Id;
                if (!successful)
                {
                    Opening.Remove(id);
                    Buffering[id] = entry;
                    return;
                }

                Opening.Remove(id);
                BufferedDone[id] = entry;
                entry.Point.Proceed(entry.Player, false);
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] 长按结束开放撤离点失败: {ex}");
            }
        }

        private void Update()
        {
            try
            {
                if (!Plugin.EnableBuffer.Value)
                    return;

                var toRemove = new List<int>();
                CollectLeavers(Buffering, toRemove);
                CollectLeavers(Opening, toRemove);
                CollectLeavers(BufferedDone, toRemove);
                for (int i = 0; i < toRemove.Count; i++)
                {
                    Buffering.Remove(toRemove[i]);
                    Opening.Remove(toRemove[i]);
                    BufferedDone.Remove(toRemove[i]);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] Update 异常: {ex}");
            }
        }

        private static void CollectLeavers(Dictionary<int, BufferedEntry> dict, List<int> toRemove)
        {
            foreach (KeyValuePair<int, BufferedEntry> kv in dict)
            {
                BufferedEntry e = kv.Value;
                if (e == null || e.Player == null || e.Point == null || !e.Point.Entered.Contains(e.Player))
                {
                    toRemove.Add(kv.Key);
                }
            }
        }
    }
}
