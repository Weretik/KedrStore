using System.Net;
using System.Net.Sockets;
using System.Text;
using BuildingBlocks.Integrations.OneC.Factory;
using Microsoft.Extensions.Configuration;
using Sales.Application.Abstractions.Employees;
using Sales.Infrastructure.Integrations.OneC;

namespace IntegrationTests.Sales.Employees;

/// <summary>
/// The real 1C answer of <c>GetEmployees</c> through the SOAP client: 1C marks it <c>sEmployees</c>, although its WSDL
/// declares another type, and sends empty contacts (spec sales/012 EM-02).
/// </summary>
public sealed class OneCEmployeeSourceTests
{
    private const string Answer = """
        <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body>
        <m:GetEmployeesResponse xmlns:m="http://www.sample-package.org">
        <m:return xsi:type="m:sEmployees" xmlns:xs="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
        <m:Employees><m:EmployeeId>АлЛуб</m:EmployeeId><m:EmployeeName>АлЛуб</m:EmployeeName><m:Email/><m:Phone/></m:Employees>
        <m:Employees><m:EmployeeId>АндрПрих</m:EmployeeId><m:EmployeeName>АндрПРИХ</m:EmployeeName><m:Email/><m:Phone/></m:Employees>
        </m:return></m:GetEmployeesResponse></soap:Body></soap:Envelope>
        """;

    [Fact]
    public async Task TheRealAnswer_IsRead()
    {
        var (listener, url) = Listen();
        using var _ = listener;
        var serving = ServeOnceAsync(listener);

        var employees = await new OneCEmployeeSource(new OneCSoapClientFactory(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OneCSoap:Endpoint"] = url, ["OneCSoap:Username"] = "test", ["OneCSoap:Password"] = "test",
            }).Build())).GetEmployeesAsync(CancellationToken.None);
        await serving;

        Assert.Equal([new OneCEmployeeDto("АлЛуб", "АлЛуб", "", ""), new OneCEmployeeDto("АндрПрих", "АндрПРИХ", "", "")],
            employees);
    }

    private static (HttpListener Listener, string Url) Listen()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var url = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/";
        probe.Stop();
        var listener = new HttpListener { Prefixes = { url } };
        listener.Start();
        return (listener, url);
    }

    private static async Task ServeOnceAsync(HttpListener listener)
    {
        var context = await listener.GetContextAsync();
        context.Response.ContentType = "text/xml; charset=utf-8";
        await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(Answer));
        context.Response.Close();
    }
}
