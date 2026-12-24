using System;
using UnityEngine;
using LaunchYourCar.Core;

namespace LaunchYourCar.Events
{
    [CreateAssetMenu(fileName = "UIRequestEvents", menuName = "LaunchYourCar/Events/UI Request Events")]
    public class UIRequestEventsSO : ScriptableObject
    {
        public event Action LaunchFromGarageRequested;
        public event Action LaunchAgainRequested;
        public event Action ReturnToGarageRequested;
        public event Action PauseRequested;
        public event Action SettingsRequested;
        public event Action ResumeRequested;
        public event Action RestartRunRequested;
        public event Action EndRunRequested;
        public event Action NitroActivateRequested;
        public event Action NitroRefillRequested;
        public event Action ExtraFuelAdRequested;
        public event Action<string> UpgradeBuyRequested;
        public event Action<string> VehicleBuyRequested;
        public event Action<string> VehicleEquipRequested;
        public event Action<string> VehicleTuneRequested;
        public event Action<int> MissionClaimRequested;
        public event Action ResultsDoubleCoinsAdRequested;
        public event Action OpenSkillTreeRequested;
        public event Action CloseSkillTreeRequested;
        public event Action<bool> CarShopOpenStateChanged;
        public event Action<string> SkillNodeBuyRequested;
        public event Action<string> PermanentPerkBuyRequested;
        public event Action OpenPrestigeModalRequested;
        public event Action ClosePrestigeModalRequested;
        public event Action ConfirmPrestigeRequested;
        public event Action<bool> SoundToggleChanged;
        public event Action<bool> HapticsToggleChanged;
        public event Action<float> ScreenShakeStrengthChanged;
        public event Action<bool> ReduceFlashingChanged;
        public event Action<bool> ReduceMotionChanged;
        public event Action<bool> ColorblindModeChanged;
        public event Action<int> TargetFpsChanged;
        public event Action<GameLanguage> LanguageChanged;
        public event Func<bool> BackKeyIntercepted;

        public void RaiseLaunchFromGarage() => LaunchFromGarageRequested?.Invoke();
        public void RaiseLaunchAgain() => LaunchAgainRequested?.Invoke();
        public void RaiseReturnToGarage() => ReturnToGarageRequested?.Invoke();
        public void RaisePause() => PauseRequested?.Invoke();
        public void RaiseSettings() => SettingsRequested?.Invoke();
        public void RaiseResume() => ResumeRequested?.Invoke();
        public void RaiseRestartRun() => RestartRunRequested?.Invoke();
        public void RaiseEndRun() => EndRunRequested?.Invoke();
        public void RaiseNitroActivate() => NitroActivateRequested?.Invoke();
        public void RaiseNitroRefill() => NitroRefillRequested?.Invoke();
        public void RaiseExtraFuelAd() => ExtraFuelAdRequested?.Invoke();
        public void RaiseUpgradeBuy(string upgradeId) => UpgradeBuyRequested?.Invoke(upgradeId);
        public void RaiseVehicleBuy(string carId) => VehicleBuyRequested?.Invoke(carId);
        public void RaiseVehicleEquip(string carId) => VehicleEquipRequested?.Invoke(carId);
        public void RaiseVehicleTune(string carId) => VehicleTuneRequested?.Invoke(carId);
        public void RaiseMissionClaim(int slotIndex) => MissionClaimRequested?.Invoke(slotIndex);
        public void RaiseResultsDoubleCoinsAd() => ResultsDoubleCoinsAdRequested?.Invoke();
        public void RaiseOpenSkillTree() => OpenSkillTreeRequested?.Invoke();
        public void RaiseCloseSkillTree() => CloseSkillTreeRequested?.Invoke();
        public void RaiseCarShopOpenStateChanged(bool isOpen) => CarShopOpenStateChanged?.Invoke(isOpen);
        public void RaiseSkillNodeBuy(string nodeId) => SkillNodeBuyRequested?.Invoke(nodeId);
        public void RaisePermanentPerkBuy(string perkId) => PermanentPerkBuyRequested?.Invoke(perkId);
        public void RaiseOpenPrestigeModal() => OpenPrestigeModalRequested?.Invoke();
        public void RaiseClosePrestigeModal() => ClosePrestigeModalRequested?.Invoke();
        public void RaiseConfirmPrestige() => ConfirmPrestigeRequested?.Invoke();
        public void RaiseSoundToggle(bool enabled) => SoundToggleChanged?.Invoke(enabled);
        public void RaiseHapticsToggle(bool enabled) => HapticsToggleChanged?.Invoke(enabled);
        public void RaiseScreenShakeStrength(float strength01) => ScreenShakeStrengthChanged?.Invoke(Mathf.Clamp01(strength01));
        public void RaiseReduceFlashing(bool enabled) => ReduceFlashingChanged?.Invoke(enabled);
        public void RaiseReduceMotion(bool enabled) => ReduceMotionChanged?.Invoke(enabled);
        public void RaiseColorblindMode(bool enabled) => ColorblindModeChanged?.Invoke(enabled);
        public void RaiseTargetFps(int fps) => TargetFpsChanged?.Invoke(fps);
        public void RaiseLanguage(GameLanguage language) => LanguageChanged?.Invoke(language);

        public bool TryInterceptBackKey()
        {
            if (BackKeyIntercepted == null) return false;
            Delegate[] list = BackKeyIntercepted.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] is Func<bool> handler && handler()) return true;
            }
            return false;
        }
    }
}
