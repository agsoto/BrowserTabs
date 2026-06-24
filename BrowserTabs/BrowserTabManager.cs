using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Runtime.InteropServices;

namespace BrowserTabs
{
    /// <summary>
    /// Retrieve, activate, and close tabs in Chromium-based browsers.
    /// </summary>
    public class BrowserTabManager
    {
        private const string ChromiumName = "chromium";

        private const string FirefoxName = "firefox";

        private const string ExplorerName = "explorer";

        private static readonly HashSet<string> ChromiumProcessNames = new(
            new[] { "msedge", "chrome", "brave", "vivaldi", "opera", ChromiumName },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> FirefoxProcessNames = new(
            new[] { FirefoxName },
            StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Retrieves open tabs from all Chromium-based, Firefox-based, and File Explorer windows,
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllBrowserWindows(cancellationToken);
                var explorerWindows = GetAllExplorerWindows(cancellationToken);
                var allWindows = browserWindows.Concat(explorerWindows).ToList();

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    allWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var tabs = GetTabsForWindow(window.hwnd, window.processId, window.browserTypeName, cancellationToken);

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                        catch (COMException)
                        {
                            // Some windows reject UI Automation handles, ignore and continue.
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Chromium tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Retrieves open tabs from all File Explorer windows.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllExplorerTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var explorerWindows = GetAllExplorerWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    explorerWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var tabs = GetTabsForWindow(window.hwnd, window.processId, ExplorerName, cancellationToken);

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                        catch (COMException)
                        {
                            // Some windows reject UI Automation handles, ignore and continue.
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Explorer tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Retrieves open tabs from all Chromium-based browser windows,
        /// using a unified logic to avoid duplicate or separate calls.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllChromiumTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllChromiumWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    browserWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var tabs = GetTabsForWindow(window.hwnd, window.processId, ChromiumName, cancellationToken);

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                        catch (COMException)
                        {
                            // Some windows reject UI Automation handles, ignore and continue.
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Chromium tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Retrieves open tabs from all Firefox-based browser windows,
        /// using a unified logic to avoid duplicate or separate calls.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects representing each open tab.</returns>
        public static List<BrowserTab> GetAllFirefoxTabs(CancellationToken cancellationToken = default)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();

            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var browserWindows = GetAllFirefoxWindows(cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                Parallel.ForEach(
                    browserWindows,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    window =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            var tabs = GetTabsForWindow(window.hwnd, window.processId, FirefoxName, cancellationToken);

                            for (int i = 0; i < tabs.Count; i++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                tabBag.Add(tabs[i]);
                            }
                        }
                        catch (ArgumentException)
                        {
                            // Process might have exited, ignore
                        }
                        catch (COMException)
                        {
                            // Some windows reject UI Automation handles, ignore and continue.
                        }
                    });
            }
            catch (OperationCanceledException)
            {
                return new List<BrowserTab>();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Firefox tabs: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }


        /// <summary>
        /// Retrieves all tabs from a specific browser window.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the window.</returns>
        private static List<BrowserTab> GetTabsFromWindow(AutomationElement mainWindow, Process process, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var tabElements = FindChromiumTabElements(mainWindow);
                int count = tabElements.Length;
                if (count > 0)
                {
                    if (cancellationToken.IsCancellationRequested)
                        return new List<BrowserTab>();

                    for (int i = 0; i < count; i++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var tabElement = tabElements[i];
                        var tab = CreateTabFromElement(tabElement, process, i);
                        if (tab != null)
                            tabs.Add(tab);
                    }
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting tabs from window: {ex}");
            }

            return tabs;
        }

        /// <summary>
        /// Retrieves all tabs from a specific File Explorer window.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the window.</param>
        /// <param name="process">Process object for Explorer.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the window.</returns>
        private static List<BrowserTab> GetExplorerTabsFromWindow(AutomationElement mainWindow, Process process, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var tabElement = mainWindow.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tab));

                if (tabElement == null)
                    return tabs;

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var tabItems = tabElement.FindAll(
                    TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));

                for (int i = 0; i < tabItems.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var tab = CreateTabFromElement(tabItems[i], process, i);
                    if (tab != null)
                        tabs.Add(tab);
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting Explorer tabs from window: {ex}");
            }

            return tabs;
        }

        /// <summary>
        /// Retrieves all tabs from Firefox browser window.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the window.</returns>
        private static List<BrowserTab> GetFirefoxTabsFromWindow(AutomationElement mainWindow, Process process, CancellationToken cancellationToken)
        {
            var tabs = new List<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                // Firefox: In both horizontal and vertical tabs, Tab element with TabItem elements is always
                // the first Tab element, so we can find it and then look through its children.
                var tabElement = mainWindow.FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tab));

                if (tabElement == null)
                    return tabs;

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var tabItems = tabElement.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));

                for (int i = 0; i < tabItems.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var tab = CreateTabFromElement(tabItems[i], process, i);
                    if (tab != null)
                        tabs.Add(tab);
                }
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting tabs from window: {ex}");
            }

            return tabs;
        }

        /// <summary>
        /// Retrieves tabs for a single browser window while keeping UI Automation work on an STA thread.
        /// </summary>
        /// <param name="hwnd">Window handle.</param>
        /// <param name="processId">Owning process ID.</param>
        /// <param name="browserTypeName">Browser type name.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>Tabs found for the window.</returns>
        private static List<BrowserTab> GetTabsForWindow(IntPtr hwnd, int processId, string browserTypeName, CancellationToken cancellationToken)
        {
            return ExecuteOnStaThread(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                var process = Process.GetProcessById(processId);
                var mainWindow = AutomationElement.FromHandle(hwnd);
                if (mainWindow is null)
                    return new List<BrowserTab>();

                if (browserTypeName == ExplorerName)
                    return GetExplorerTabsFromWindow(mainWindow, process, cancellationToken);

                if (browserTypeName == FirefoxName)
                    return GetFirefoxTabsFromWindow(mainWindow, process, cancellationToken);

                return !IsWindowMinimized(hwnd)
                    ? GetTabsFromWindow(mainWindow, process, cancellationToken)
                    : GetTabsFromWindowMinimized(mainWindow, process, hwnd, cancellationToken);
            }, cancellationToken);
        }

        /// <summary>
        /// Executes UI Automation code on an STA thread to avoid COM apartment issues.
        /// </summary>
        /// <typeparam name="T">Return type.</typeparam>
        /// <param name="action">Action to execute.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>Result of the action.</returns>
        private static T ExecuteOnStaThread<T>(Func<T> action, CancellationToken cancellationToken)
        {
            Exception? capturedException = null;
            T result = default!;
            using var completed = new ManualResetEventSlim();

            var thread = new Thread(() =>
            {
                try
                {
                    result = action();
                }
                catch (Exception ex)
                {
                    capturedException = ex;
                }
                finally
                {
                    completed.Set();
                }
            });

            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();

            completed.Wait(cancellationToken);

            if (capturedException != null)
                throw capturedException;

            return result;
        }

        /// <summary>
        /// Finds Chromium tab items using progressively broader UI Automation selectors.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <returns>Array of tab AutomationElements.</returns>
        private static AutomationElement[] FindChromiumTabElements(AutomationElement mainWindow)
        {
            var tabCondition = new OrCondition(
                new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeTab"), // Microsoft Edge
                new PropertyCondition(AutomationElement.ClassNameProperty, "Tab") // Chrome, some Chromium builds
            );

            var tabElements = mainWindow.FindAll(TreeScope.Descendants, tabCondition);
            if (tabElements.Count > 0)
                return tabElements.Cast<AutomationElement>().ToArray();

            var tabControlCondition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tab);
            var tabControls = mainWindow.FindAll(TreeScope.Descendants, tabControlCondition);
            foreach (AutomationElement tabControl in tabControls)
            {
                var tabItems = tabControl.FindAll(
                    TreeScope.Children,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));
                if (tabItems.Count > 0)
                    return tabItems.Cast<AutomationElement>().ToArray();
            }

            var descendantTabItems = mainWindow.FindAll(
                TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));
            return descendantTabItems.Cast<AutomationElement>().ToArray();
        }

        /// <summary>
        /// Retrieves all tabs from a minimized browser window, specifically handling Edge's minimized tabs.
        /// This is currently unable to retrieve tabs from minimized windows in Chrome, and possibly other browsers like Brave, etc.
        /// </summary>
        /// <param name="mainWindow">AutomationElement representing the browser window.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="hwnd">The window handle for restoring the window before activating the tab.</param>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of BrowserTab objects found in the minimized window.</returns>
        private static List<BrowserTab> GetTabsFromWindowMinimized(AutomationElement mainWindow, Process process, IntPtr hwnd, CancellationToken cancellationToken)
        {
            var tabBag = new ConcurrentBag<BrowserTab>();
            try
            {
                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var elementConditions = new OrCondition(
                    new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeVerticalTabContainerView"),
                    new PropertyCondition(AutomationElement.ClassNameProperty, "EdgeTabStripRegionView")
                );

                var matchedElements = mainWindow.FindAll(TreeScope.Descendants, elementConditions);

                if (matchedElements.Count == 0)
                    return new List<BrowserTab>();

                if (cancellationToken.IsCancellationRequested)
                    return new List<BrowserTab>();

                var elementsArray = matchedElements.Cast<AutomationElement>().ToArray();
                Parallel.ForEach(
                    elementsArray,
                    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                    element =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var stack = new Stack<AutomationElement>();
                        stack.Push(element);

                        while (stack.Count > 0)
                        {
                            cancellationToken.ThrowIfCancellationRequested();

                            var current = stack.Pop();
                            // Only check children, not all descendants, for performance
                            var child = TreeWalker.RawViewWalker.GetFirstChild(current);
                            while (child != null)
                            {
                                cancellationToken.ThrowIfCancellationRequested();

                                // Check if an Edge tab item
                                if (child.Current.ClassName == "EdgeTab" &&
                                    child.Current.ControlType == ControlType.TabItem)
                                {
                                    var tab = CreateTabFromElement(child, process, 0, hwnd, isTabMinimized: true);
                                    if (tab != null)
                                        tabBag.Add(tab);
                                }
                                stack.Push(child);
                                child = TreeWalker.RawViewWalker.GetNextSibling(child);
                            }
                        }
                    });
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error getting tabs from minimized window: {ex}");
            }

            return new List<BrowserTab>(tabBag);
        }

        /// <summary>
        /// Creates a BrowserTab object from an AutomationElement representing a tab.
        /// </summary>
        /// <param name="tabElement">AutomationElement for the tab.</param>
        /// <param name="process">Process object for the browser.</param>
        /// <param name="index">Tab index.</param>
        /// <param name="hwnd">The window handle for restoring the window before activating the tab.</param>
        /// <param name="isTabMinimized">Is the tab part of a minimized window</param>
        /// <returns>BrowserTab object or null if invalid.</returns>
        private static BrowserTab? CreateTabFromElement(AutomationElement tabElement, Process process, int index, IntPtr hwnd = default, bool isTabMinimized = false)
        {
            try
            {
                var name = tabElement.GetCurrentPropertyValue(AutomationElement.NameProperty) as string;
                if (string.IsNullOrEmpty(name) || name == "New Tab" || name.Contains("about:blank"))
                    return null;

                return new BrowserTab
                {
                    Id = $"{process.Id}_{index}",
                    Title = name,
                    IsMinimized = isTabMinimized,
                    AutomationElement = tabElement,
                    Hwnd = hwnd,
                    BrowserName = process.ProcessName
                };
            }
            catch (ElementNotAvailableException ex)
            {
                Console.Error.WriteLine($"Element not available: {ex}");
                return null;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error creating tab from element: {ex}");
                return null;
            }
        }

        /// <summary>
        /// Finds all top-level browser windows for Chromium and Firefox type browsers.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId, string browserTypeName)> GetAllBrowserWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int, string)>();
            var windowHandles = new List<(IntPtr hwnd, uint pid)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            Task.Run(() =>
            {
                NativeMethods.EnumWindows((hwnd, lParam) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    windowHandles.Add((hwnd, pid));

                    return true;

                }, IntPtr.Zero);
            }, cancellationToken).Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (ChromiumProcessNames.Contains(process.ProcessName) || FirefoxProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                if (process.ProcessName == FirefoxName)
                                {
                                    browserWindows.Add((window.hwnd, (int)window.pid, FirefoxName));
                                }
                                else
                                {
                                    browserWindows.Add((window.hwnd, (int)window.pid, ChromiumName));
                                }
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int, string)>(browserWindows);
        }

        /// <summary>
        /// Finds all top-level File Explorer windows on the system.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId, string browserTypeName)> GetAllExplorerWindows(CancellationToken cancellationToken)
        {
            var explorerWindows = new ConcurrentBag<(IntPtr, int, string)>();
            var windowHandles = new List<(IntPtr hwnd, uint pid)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            Task.Run(() =>
            {
                NativeMethods.EnumWindows((hwnd, lParam) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    windowHandles.Add((hwnd, pid));

                    return true;

                }, IntPtr.Zero);
            }, cancellationToken).Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int, string)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (process.ProcessName.Equals(ExplorerName, StringComparison.OrdinalIgnoreCase))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                explorerWindows.Add((window.hwnd, (int)window.pid, ExplorerName));
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int, string)>(explorerWindows);
        }

        /// <summary>
        /// Finds all top-level Chromium browser windows on the system.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId)> GetAllChromiumWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int)>();
            var windowHandles = new List<(IntPtr hwnd, uint pid)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Task.Run(() =>
            {
                NativeMethods.EnumWindows((hwnd, lParam) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    windowHandles.Add((hwnd, pid));

                    return true;

                }, IntPtr.Zero);
            }, cancellationToken).Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (ChromiumProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                browserWindows.Add((window.hwnd, (int)window.pid));
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int)>(browserWindows);
        }

        /// <summary>
        /// Finds all top-level Firefox browser windows on the system.
        /// </summary>
        /// <param name="cancellationToken">Token to cancel the operation.</param>
        /// <returns>List of tuples containing window handle and process ID.</returns>
        private static List<(IntPtr hwnd, int processId)> GetAllFirefoxWindows(CancellationToken cancellationToken)
        {
            var browserWindows = new ConcurrentBag<(IntPtr, int)>();
            var windowHandles = new List<(IntPtr hwnd, uint pid)>();

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Task.Run(() =>
            {
                NativeMethods.EnumWindows((hwnd, lParam) =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    uint pid;
                    NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                    windowHandles.Add((hwnd, pid));

                    return true;

                }, IntPtr.Zero);
            }, cancellationToken).Wait(cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return new List<(IntPtr, int)>();

            Parallel.ForEach(
                windowHandles,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = cancellationToken },
                window =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        var process = Process.GetProcessById((int)window.pid);
                        if (FirefoxProcessNames.Contains(process.ProcessName))
                        {
                            int length = NativeMethods.GetWindowTextLength(window.hwnd);
                            if (length > 0)
                            {
                                browserWindows.Add((window.hwnd, (int)window.pid));
                            }
                        }
                    }
                    catch (ArgumentException)
                    {
                        // Process might have exited, ignore
                    }
                });

            return new List<(IntPtr, int)>(browserWindows);
        }


        /// <summary>
        /// Determines whether the specified window is minimized.
        /// </summary>
        /// <param name="hwnd">Window handle.</param>
        /// <returns>True if the window is minimized; otherwise, false.</returns>
        private static bool IsWindowMinimized(IntPtr hwnd)
        {
            var placement = new NativeMethods.WINDOWPLACEMENT();
            placement.length = Marshal.SizeOf(typeof(NativeMethods.WINDOWPLACEMENT));
            if (NativeMethods.GetWindowPlacement(hwnd, ref placement))
                return placement.showCmd == NativeMethods.SW_SHOWMINIMIZED;
            return false;
        }
    }
}
