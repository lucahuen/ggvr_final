using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;


#if UNITY_EDITOR
using UnityEditor;
#endif

public class PlayerQuestionnaireManager : MonoBehaviour
{
    public static PlayerQuestionnaireManager Instance { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject panelAge;
    [SerializeField] private GameObject panelGender;
    [SerializeField] private GameObject panelHandedness;
    [SerializeField] private GameObject panelExperienceVRGames;
    [SerializeField] private GameObject panelExperienceHandGestures;
    [SerializeField] private GameObject panelSummary;

    [Header("UI input field")]
    [SerializeField] private TMP_InputField ageInputField;
    [SerializeField] private TMP_Dropdown genderDropdown;
    [SerializeField] private TMP_Dropdown handednessDropdown;
    [SerializeField] private TMP_Dropdown expVRGamesDropdown;
    [SerializeField] private TMP_Dropdown expHandGesturesDropdown;

    [Header("Warning Object")]
    [SerializeField] private TMP_Text warningText;
    private Coroutine warningCoroutine = null;

    [Header("Summary Panel")]
    [SerializeField] private TMP_Text ageValueText;
    [SerializeField] private TMP_Text genderValueText;
    [SerializeField] private TMP_Text handednessValueText;
    [SerializeField] private TMP_Text expVRGamesValueText;
    [SerializeField] private TMP_Text expHandGesturesValueText;

    private List<GameObject> panels;
    private int currentPanelIndex = 0;



    private SessionQuestionnaire answers = new SessionQuestionnaire();
    public SessionQuestionnaire GetAnswers() => answers;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        panels = new List<GameObject>
        {
            panelAge, panelGender, panelHandedness,
            panelExperienceVRGames, panelExperienceHandGestures, panelSummary
        };
        
        foreach (GameObject panel in panels)
            panel.SetActive(false);
        panels[currentPanelIndex].SetActive(true);

        warningText.gameObject.SetActive(false);
    }

    private void Update()
    {
        // debug: call OnConfirm when pressing spacebar
        if (Keyboard.current.periodKey.wasPressedThisFrame)
        {
            OnConfirm();
        }
    }



    public void OnAgeSubmitted()
    {
        if (int.TryParse(ageInputField.text, out int age) && age > 7 && age < 100)
        {
            answers.age = age;
            ShowNextPanel();
        }
        else ShowWarning("Age is not Valid");
    }


    public void OnGenderSubmitted() =>
        HandleDropdownSubmit(genderDropdown, v => answers.gender = v);


    public void OnHandednessSelected() =>
    HandleDropdownSubmit(handednessDropdown, v => answers.handedness = v);


    public void OnExperienceInVRGamesSelected() =>
    HandleDropdownSubmit(expVRGamesDropdown, v => answers.experienceInVR = v);



    public void OnExperienceInHandGesturesSelected() =>
    HandleDropdownSubmit(expHandGesturesDropdown, v => answers.experienceInMakingGestures = v);


    public void OnConfirm()
    {
        answers.timestamp = System.DateTime.UtcNow.ToString("o");
        answers.sessionId = System.Guid.NewGuid().ToString();
        StartCoroutine(SubmitData(answers));
        SceneManager.LoadScene("PrototypeLevel");
    }

    private void ShowNextPanel()
    {
        currentPanelIndex+=1;
        if (currentPanelIndex >= panels.Count)
            currentPanelIndex = panels.Count - 1;
        foreach (GameObject p in panels)
        {
            p.SetActive(false);
        }
        if (currentPanelIndex == panels.Count - 1)
            setSummaryValues();
        panels[currentPanelIndex].SetActive(true);
    }

    private void setSummaryValues()
    {
        ageValueText.text = answers.age.ToString();
        genderValueText.text = answers.gender;
        handednessValueText.text = answers.handedness;
        expVRGamesValueText.text = answers.experienceInVR;
        expHandGesturesValueText.text = answers.experienceInMakingGestures;
    }

    public void ShowLastPanel()
    {
        currentPanelIndex -= 1;
        if (currentPanelIndex < 0)
            currentPanelIndex = 0;

        foreach (GameObject p in panels)
        {
            p.SetActive(false);
        }
        panels[currentPanelIndex].SetActive(true);
    }


    private IEnumerator SubmitData(SessionQuestionnaire data)
    {
        // TODO save Data
        Debug.Log(data); 
        yield return null;
    }

    private IEnumerator HideWarningAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        warningText.gameObject.SetActive(false);
        warningCoroutine = null;
    }

    private void ShowWarning(string message)
    {
        warningText.gameObject.SetActive(true);
        warningText.text = message;

        if (warningCoroutine != null)
            StopCoroutine(warningCoroutine);

        warningCoroutine = StartCoroutine(HideWarningAfterDelay(2f));
        Debug.LogWarning(message);
    }

    private bool ValidateDropdownInput(TMP_Dropdown menu)
    {
        return menu.value!=0;
    }

    private void HandleDropdownSubmit(TMP_Dropdown dropdown, System.Action<string> assign)
    {
        if (!ValidateDropdownInput(dropdown))
        {
            ShowWarning("Please select an option");
            return;
        }
        assign(dropdown.options[dropdown.value].text);
        ShowNextPanel();
    }

    public void onExit()
    {
        #if UNITY_EDITOR
                EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif   
    }
 } 

