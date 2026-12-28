namespace Sales.Application.Features.OneCSync.Jobs;

public sealed record OneCEmployeesSyncResult(int Added, int Updated, int Removed, int Skipped);
