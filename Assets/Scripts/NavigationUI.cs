using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Navigation UI controller.
///
/// Setup in Unity:
///   1. Create a Canvas (Screen Space - Overlay).
///   2. Add an InputPanel with two InputFields (start, end) and a "Navigate" Button.
///   3. Add an InstructionsPanel with a Text for the step, a Text for the counter,
///      and Prev/Next buttons.
///   4. Add a status Text anywhere on the canvas.
///   5. Assign all references in the Inspector, along with the SimpleRouteVisualizer.
/// </summary>
public class NavigationUI : MonoBehaviour
{
    [Header("Route Visualizer")]
    [SerializeField] private SimpleRouteVisualizer routeVisualizer;

    [Header("Input Panel")]
    [SerializeField] private InputField startInputField;
    [SerializeField] private InputField endInputField;
    [SerializeField] private Button navigateButton;

    [Header("Instructions Panel")]
    [SerializeField] private GameObject instructionsPanel;
    [SerializeField] private Text instructionText;
    [SerializeField] private Text stepCounterText;
    [SerializeField] private Button prevStepButton;
    [SerializeField] private Button nextStepButton;

    [Header("Status")]
    [SerializeField] private Text statusText;

    private List<string> instructions = new List<string>();
    private int currentStep = 0;

    void Start()
    {
        navigateButton.onClick.AddListener(OnNavigateClicked);
        prevStepButton.onClick.AddListener(PrevStep);
        nextStepButton.onClick.AddListener(NextStep);

        routeVisualizer.OnRouteReady += OnRouteReady;
        routeVisualizer.OnRouteFailed += OnRouteFailed;

        instructionsPanel.SetActive(false);
        SetStatus("Enter a start and destination to begin navigation.");
    }

    void OnDestroy()
    {
        if (routeVisualizer == null) return;
        routeVisualizer.OnRouteReady -= OnRouteReady;
        routeVisualizer.OnRouteFailed -= OnRouteFailed;
    }

    private void OnNavigateClicked()
    {
        string start = startInputField.text.Trim();
        string end = endInputField.text.Trim();

        if (string.IsNullOrEmpty(start) || string.IsNullOrEmpty(end))
        {
            SetStatus("Please enter both a start location and a destination.");
            return;
        }

        routeVisualizer.startLocationName = start;
        routeVisualizer.endLocationName = end;

        SetStatus("Searching for route...");
        navigateButton.interactable = false;
        instructionsPanel.SetActive(false);

        routeVisualizer.GenerateRouteFromLocationNames();
    }

    private void OnRouteReady(List<string> steps)
    {
        instructions = steps;
        currentStep = 0;
        navigateButton.interactable = true;

        if (steps.Count > 0)
        {
            instructionsPanel.SetActive(true);
            SetStatus("Route found.");
            UpdateInstructionDisplay();
        }
        else
        {
            instructionsPanel.SetActive(false);
            SetStatus("Route found, but no step instructions available.");
        }
    }

    private void OnRouteFailed()
    {
        navigateButton.interactable = true;
        SetStatus("Could not find a route. Check the location names and try again.");
    }

    private void UpdateInstructionDisplay()
    {
        if (instructions.Count == 0) return;

        instructionText.text = instructions[currentStep];
        stepCounterText.text = $"Step {currentStep + 1} / {instructions.Count}";

        prevStepButton.interactable = currentStep > 0;
        nextStepButton.interactable = currentStep < instructions.Count - 1;
    }

    private void NextStep()
    {
        if (currentStep < instructions.Count - 1)
        {
            currentStep++;
            UpdateInstructionDisplay();
        }
    }

    private void PrevStep()
    {
        if (currentStep > 0)
        {
            currentStep--;
            UpdateInstructionDisplay();
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
