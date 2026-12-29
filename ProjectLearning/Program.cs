
 

// ==========================================
// 1. Actor
// ==========================================

public sealed record Actor(string Name);

// ==========================================
// 2. Actor Context Contract
// ==========================================

public interface IActorContextAccessor
{
    Actor? CurrentActor { get; }

    IDisposable BeginScope(Actor actor);
}

// ==========================================
// 3. Actor Context Implementation
// ==========================================

public sealed class ActorContextAccessor : IActorContextAccessor
{
    private readonly AsyncLocal<Actor?> _currentActor = new();

    public Actor? CurrentActor => _currentActor.Value;

    public IDisposable BeginScope(Actor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        // Save the previous actor.
        var previousActor = _currentActor.Value;

        // Set the new actor.
        _currentActor.Value = actor;

        // Return an object responsible for restoring
        // the previous actor when disposed.
        return new ActorScope(_currentActor, previousActor);
    }

    private sealed class ActorScope(
        AsyncLocal<Actor?> currentActor,
        Actor? previousActor) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;

            // Restore the previous actor.
            currentActor.Value = previousActor;

            _disposed = true;
        }
    }
}

// ==========================================
// 4. Console Application
// ==========================================

public class Program
{
    public static async Task Main()
    {
        var accessor = new ActorContextAccessor();

        var systemActor = new Actor("System");
        var adminActor = new Actor("Admin");
        var backgroundActor = new Actor("Background Worker");

        Console.WriteLine("=== START ===");

        PrintActor(accessor, "Initial state");

        // ----------------------------------
        // CYCLE 1: Start a background job
        // ----------------------------------

        Console.WriteLine("\n=== CYCLE 1: SYSTEM SCOPE ===");

        using (accessor.BeginScope(systemActor))
        {
            PrintActor(accessor, "Inside System scope");

            // ----------------------------------
            // CYCLE 2: Async operation
            // ----------------------------------

            Console.WriteLine("\n=== CYCLE 2: ASYNC OPERATION ===");

            await DoAsyncWork(accessor);

            // ----------------------------------
            // CYCLE 3: Nested scope
            // ----------------------------------

            Console.WriteLine("\n=== CYCLE 3: NESTED SCOPE ===");

            using (accessor.BeginScope(adminActor))
            {
                PrintActor(accessor, "Inside Admin scope");

                await Task.Delay(500);

                PrintActor(accessor, "Admin scope after await");
            }

            PrintActor(accessor, "After Admin scope");

            // ----------------------------------
            // CYCLE 4: Child task
            // ----------------------------------

            Console.WriteLine("\n=== CYCLE 4: CHILD TASK ===");

            await Task.Run(async () =>
            {
                PrintActor(accessor, "Child task inherited actor");

                using (accessor.BeginScope(backgroundActor))
                {
                    PrintActor(accessor, "Inside Background scope");

                    await Task.Delay(500);

                    PrintActor(accessor, "Background scope after await");
                }

                PrintActor(accessor, "After Background scope");
            });

            PrintActor(accessor, "Back in parent task");
        }

        PrintActor(accessor, "After System scope");

        // ----------------------------------
        // CYCLE 5: Exception handling
        // ----------------------------------

        Console.WriteLine("\n=== CYCLE 5: EXCEPTION ===");

        try
        {
            using (accessor.BeginScope(systemActor))
            {
                PrintActor(accessor, "Before exception");

                throw new InvalidOperationException("Something went wrong!");
            }
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Caught: {exception.Message}");
        }

        PrintActor(accessor, "After exception");

        Console.WriteLine("\n=== END ===");
    }

    private static async Task DoAsyncWork(
        IActorContextAccessor accessor)
    {
        PrintActor(accessor, "Before await");

        await Task.Delay(1000);

        PrintActor(accessor, "After await");
    }

    private static void PrintActor(
        IActorContextAccessor accessor,
        string message)
    {
        var actorName = accessor.CurrentActor?.Name ?? "NULL";

        Console.WriteLine($"{message,-35} => {actorName}");
    }
}
