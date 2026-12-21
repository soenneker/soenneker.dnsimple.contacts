using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.DNSimple.Contacts.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.DNSimple.Contacts.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class DNSimpleContactsUtilTests : HostedUnitTest
{
    private readonly IDNSimpleContactsUtil _util;

    public DNSimpleContactsUtilTests(Host host) : base(host)
    {
        _util = Resolve<IDNSimpleContactsUtil>(true);
    }

    [Test]
    public void Default()
    {

    }

    [Test]
    public async Task Requests_follow_the_current_client_and_account(CancellationToken cancellationToken)
    {
        using var provider = new RecordingClientProvider();
        using var config = new ConfigurationManager();
        config["DNSimple:AccountId"] = "456";
        var util = new DNSimpleContactsUtil(provider, config);

        await util.Get(23, cancellationToken);
        Uri first = provider.LastRequest!;
        await util.Get(23, cancellationToken);
        if (provider.LastRequest != first || first.Host != "first.invalid" || !first.AbsolutePath.StartsWith("/v2/456/", StringComparison.Ordinal))
            throw new InvalidOperationException("Unexpected configured account route.");

        provider.ReplaceClient();
        await util.Get(23, cancellationToken);
        if (provider.LastRequest?.Host != "second.invalid" || provider.LastRequest.AbsolutePath != first.AbsolutePath)
            throw new InvalidOperationException("A previous client was reused.");

        await util.Delete(789, 42, cancellationToken);
        if (provider.LastRequest.AbsolutePath != "/v2/789/contacts/42")
            throw new InvalidOperationException("An explicit account was ignored.");
    }
}
