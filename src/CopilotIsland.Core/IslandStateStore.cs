namespace CopilotIsland.Core;

public sealed class IslandStateStore
{
    private readonly object gate = new();
    private IslandViewState currentState;

    public IslandStateStore(IslandViewState initialState)
    {
        currentState = initialState;
    }

    public event EventHandler<IslandViewState>? StateChanged;

    public IslandViewState CurrentState
    {
        get
        {
            lock (gate)
            {
                return currentState;
            }
        }
    }

    public IslandViewState Apply(IslandEvent islandEvent)
    {
        IslandViewState nextState;

        lock (gate)
        {
            nextState = IslandStateReducer.Apply(currentState, islandEvent);
            currentState = nextState;
        }

        StateChanged?.Invoke(this, nextState);
        return nextState;
    }
}
