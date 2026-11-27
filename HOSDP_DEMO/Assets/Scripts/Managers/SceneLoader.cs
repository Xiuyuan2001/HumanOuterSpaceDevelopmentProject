using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SceneLoader : MonoBehaviour
{
    [SerializeField] private SharedInventoryUI sharedInventory;
    [SerializeField] private InputSystemUIInputModule input;
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private TMP_Text feedback;
    [SerializeField] private Button retryButton;

    private EventSystem eventSystem;
    private RoomUI currentRoom;
    private AlchemyRoom currentRoomId;
    private bool ready;
    private bool loading;

    private void Start()
    {
        if (feedbackPanel == null || feedback == null || retryButton == null)
        {
            Debug.LogError("Persistent 缺少加载提示或重试按钮引用。", this);
            return;
        }

        retryButton.onClick.AddListener(StartGame);
        StartGame();
    }

    private void StartGame()
    {
        if (!ready)
        {
            try
            {
                if (sharedInventory == null || input == null || !input.TryGetComponent(out eventSystem) ||
                    !eventSystem.isActiveAndEnabled)
                    throw new InvalidOperationException("Persistent 缺少共享界面或配套的输入模块。");

                sharedInventory.Initialize();
                ready = true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"初始化 Persistent 失败\n{exception}", this);
                ShowFeedback("启动失败，请重试。", true);
                return;
            }
        }

        Request(AlchemyRoom.Table);
    }

    internal void Request(AlchemyRoom room)
    {
        if (!ready || loading || (currentRoom != null && currentRoomId == room))
            return;

        loading = true;
        sharedInventory.Drag.Cancel();
        eventSystem.SetSelectedGameObject(null);
        input.enabled = false;
        ShowFeedback("正在进入…");
        StartCoroutine(SwitchRoom(room));
    }

    private IEnumerator SwitchRoom(AlchemyRoom room)
    {
        var path = $"Assets/Scenes/{room}.unity";
        var targetScene = SceneManager.GetSceneByPath(path);
        var loadedHere = !targetScene.IsValid() || !targetScene.isLoaded;
        if (loadedHere)
        {
            var load = BeginSceneOperation(() => LoadRoom(path), path);
            if (load == null)
            {
                FinishSwitch(false);
                yield break;
            }

            yield return load;
            targetScene = SceneManager.GetSceneByPath(path);
        }

        var targetRoom = PrepareTarget(targetScene, path);
        if (targetRoom == null)
        {
            if (loadedHere && targetScene.IsValid() && targetScene.isLoaded)
                yield return BeginSceneOperation(() => SceneManager.UnloadSceneAsync(targetScene), path);

            FinishSwitch(false);
            yield break;
        }

        var previousRoom = currentRoom;
        if (previousRoom != null)
        {
            previousRoom.Leave();
            previousRoom.Present(false);
        }

        currentRoom = targetRoom;
        currentRoomId = room;
        sharedInventory.Enter(targetRoom);
        targetRoom.Present(true);

        if (previousRoom != null)
        {
            var previousScene = previousRoom.gameObject.scene;
            yield return BeginSceneOperation(() => SceneManager.UnloadSceneAsync(previousScene), previousScene.path);
        }

        FinishSwitch(true);
    }

    private static AsyncOperation LoadRoom(string path)
    {
        if (!Application.CanStreamedLevelBeLoaded(path))
            throw new InvalidOperationException("目标场景未加入构建场景列表。");

        return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
    }

    private RoomUI PrepareTarget(Scene targetScene, string path)
    {
        try
        {
            if (!targetScene.IsValid() || !targetScene.isLoaded)
                throw new InvalidOperationException("目标场景未加载。");

            RoomUI room = null;
            foreach (var root in targetScene.GetRootGameObjects())
            {
                if (!root.TryGetComponent<RoomUI>(out var candidate))
                    continue;
                if (room != null)
                    throw new InvalidOperationException("目标场景必须只有一个 RoomUI 根对象。");

                room = candidate;
            }

            if (room == null)
                throw new InvalidOperationException("目标场景缺少 RoomUI 根对象。");

            room.Prepare(this, sharedInventory.Session, sharedInventory.Drag);
            if (SceneManager.GetActiveScene() != targetScene && !SceneManager.SetActiveScene(targetScene))
                throw new InvalidOperationException("无法将目标设为活动场景。");

            return room;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"装配场景失败 {path}\n{exception}", this);
            return null;
        }
    }

    private AsyncOperation BeginSceneOperation(Func<AsyncOperation> begin, string path)
    {
        try
        {
            var operation = begin();
            if (operation == null)
                throw new InvalidOperationException("Unity 未启动场景操作。");

            return operation;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"场景操作失败 {path}\n{exception}", this);
            return null;
        }
    }

    private void FinishSwitch(bool succeeded)
    {
        if (succeeded)
            ShowFeedback(string.Empty);
        else
            ShowFeedback("场景加载失败，请重试。", currentRoom == null);

        input.enabled = true;
        loading = false;
    }

    private void ShowFeedback(string message, bool canRetry = false)
    {
        feedback.text = message;
        feedbackPanel.SetActive(message.Length > 0);
        retryButton.gameObject.SetActive(canRetry);
    }
}
