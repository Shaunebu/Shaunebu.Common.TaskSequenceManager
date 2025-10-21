using Shaunebu.Common.TaskSequenceManager;
using Shaunebu.Common.TaskSequenceManager.Models;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.CursorVisible = false;
Console.WriteLine("🚀 TaskSequenceManager Dashboard Demo\n");

// Create the task sequence manager
var taskManager = new TaskSequenceManager()
{
    MaxDegreeOfParallelism = 2,
    GlobalTimeout = TimeSpan.FromSeconds(30)
};

// Subscribe to events with dashboard updates
taskManager.TaskStarted += t => DrawDashboard(taskManager.Tasks);
taskManager.TaskCompleted += t => DrawDashboard(taskManager.Tasks);
taskManager.TaskFailed += (t, ex) => DrawDashboard(taskManager.Tasks);
taskManager.ProgressChanged += p => DrawProgressBar(p);

void DrawProgressBar(double progress)
{
    const int barWidth = 40;
    int filled = (int)(progress / 100 * barWidth);
    Console.SetCursorPosition(0, 2); // Keep progress bar at fixed line
    Console.Write("[");
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.Write(new string('█', filled));
    Console.ResetColor();
    Console.Write(new string('-', barWidth - filled));
    Console.Write($"] {progress:0.##}%   \r"); // Extra spaces to overwrite previous chars
    if (progress >= 100) Console.WriteLine();
}

void DrawDashboard(IReadOnlyList<TaskItem> tasks)
{
    Console.SetCursorPosition(0, 4);
    Console.WriteLine("=== Task Dashboard ===\n");

    foreach (var t in tasks.OrderBy(t => t.Phase).ThenByDescending(t => t.Priority))
    {
        var status = t.IsCompleted
            ? t.IsSuccessful ? "✅ Success" : "❌ Failed"
            : "⏳ Running / Pending";

        Console.WriteLine($"[{t.Phase ?? "General"} | Priority {t.Priority}] {t.Name} - {status}");
    }

    Console.WriteLine("\n=====================\n");
}

// Add tasks with Phases and Priorities
taskManager.AddTask(
    async token =>
    {
        await Task.Delay(1000, token);
        Console.WriteLine("Task A executed!");
    },
    name: "Task A",
    phase: "Initialization",
    priority: 2
);

taskManager.AddTask(
    async token =>
    {
        await Task.Delay(1500, token);
        Console.WriteLine("Task B executed!");
    },
    name: "Task B",
    phase: "Processing",
    priority: 1,
    dependencies: new[] { "Task A" }
);

// Task C with retries
var taskC = taskManager.AddTask(
    async token =>
    {
        await Task.Delay(500, token);
        Console.WriteLine("Task C executed!");
        throw new InvalidOperationException("Simulated failure");
    },
    name: "Task C",
    phase: "Processing",
    priority: 2,
    maxRetries: 2,
    dependencies: new[] { "Task A" }
);

// Set retry event for Task C
taskC.OnTaskRetry = (t, attempt, ex) =>
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ {t.Name} retry {attempt} due to: {ex.Message}");
    Console.ResetColor();
};

taskManager.AddTask(
    async token =>
    {
        await Task.Delay(700, token);
        Console.WriteLine("Task D executed!");
    },
    name: "Task D",
    phase: "Finalization",
    priority: 1,
    dependencies: new[] { "Task B", "Task C" }
);

// Display final dashboard grouped by phase
void DisplayDashboard()
{
    Console.WriteLine("\n📊 Task Dashboard:");
    var grouped = taskManager.Tasks
        .OrderByDescending(t => t.Priority)
        .GroupBy(t => t.Phase ?? "None");

    foreach (var group in grouped)
    {
        Console.WriteLine($"\n🗂 Phase: {group.Key}");
        foreach (var task in group)
        {
            string status = task.IsCompleted
                ? task.IsSuccessful ? "✅ Completed" : "❌ Failed"
                : "⏳ Pending";
            Console.WriteLine($" - {task.Name} (Priority: {task.Priority}) → {status}");
        }
    }
}

Console.WriteLine("\n🏁 Starting Task Sequence...\n");

using var cts = new CancellationTokenSource();

try
{
    await taskManager.RunAsync(cts.Token);
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"\n⚠️ Task sequence terminated: {ex.Message}");
    Console.ResetColor();
}

// Final dashboard
DisplayDashboard();

// Export tasks to JSON
var json = taskManager.ToJson();
Console.WriteLine("\n📄 Task sequence JSON:");
Console.WriteLine(json);

// Optional: visualize dependencies in DOT format
var dotGraph = taskManager.DependencyGraphDot();
Console.WriteLine("\n🗂 Dependency Graph DOT:");
Console.WriteLine(dotGraph);

Console.ReadLine();
