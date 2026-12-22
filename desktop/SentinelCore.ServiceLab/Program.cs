using SentinelCore.ServiceLab;

// Explicit finite lab entry points only. Default invocation never starts a worker.
if (args.Length == 1 && args[0] == "--monitoring-lab-child")
    return await MonitoringProcessLab.RunChildAsync();
if (args.Length == 1 && args[0] == "--machine-session-lab-authorized")
    return await MachineSessionEntry.RunAsync();
return 3;
