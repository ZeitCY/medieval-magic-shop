using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using static UnityEngine.GraphicsBuffer;

public enum SceneState
{
    Work,
    store,
}
public class InGameSceneManger : MonoBehaviour
{
    public static InGameSceneManger instance;
    public SceneState sceneState = SceneState.Work;
    public Camera mainCamera;
    public List<Transform> scenePositions = new List<Transform>();
    public bool isShopOpen = false;
    private int currentSceneIndex;
    private bool isMove = false;
    [SerializeField] private float LerpSpeed;

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        if (isMove)
        {
            MoveTotarget();
            isMove = false;
        }
        if (Input.GetKeyDown(KeyCode.A))
        {
            MoveToStore();
        }
        if (Input.GetKeyDown(KeyCode.D))
        {
            MoveToWork();
        }
    }

    public void RemoveCourseRecord()
    {
        PlayerPrefs.DeleteAll(); // 删掉所有的 PlayerPrefs
    }

    void MoveTotarget()
    {
        mainCamera.transform.DOMove(new Vector3(scenePositions[currentSceneIndex].position.x, mainCamera.transform.position.y, mainCamera.transform.position.z), 1f).SetEase(Ease.OutQuad);
    }

    public void MoveToStore()
    {
        sceneState = SceneState.store;
        currentSceneIndex = 0;
        isMove = true;
        if (OperateManager.instance.manageState == ManageState.None)
            OperateManager.instance.OpenStore();

    }

    public void MoveToWork()
    {
        sceneState = SceneState.Work;
        currentSceneIndex = 1;
        isMove = true;
    }
}

