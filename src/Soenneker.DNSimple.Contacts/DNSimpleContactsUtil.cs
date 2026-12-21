using Microsoft.Extensions.Configuration;
using Soenneker.DNSimple.Contacts.Abstract;
using Soenneker.DNSimple.OpenApiClient;
using Soenneker.DNSimple.OpenApiClient.Item;
using Soenneker.DNSimple.OpenApiClient.Item.Contacts;
using Soenneker.DNSimple.OpenApiClient.Item.Contacts.Item;
using Soenneker.DNSimple.OpenApiClient.Models;
using Soenneker.DNSimple.OpenApiClientUtil.Abstract;
using Soenneker.Extensions.Configuration;
using System;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Extensions.ValueTask;
using Soenneker.Extensions.Task;

namespace Soenneker.DNSimple.Contacts;

///<inheritdoc cref="IDNSimpleContactsUtil"/>
public sealed class DNSimpleContactsUtil : IDNSimpleContactsUtil
{
    private readonly IDNSimpleOpenApiClientUtil _clientUtil;
    private readonly int _accountId;
    private volatile Tuple<DNSimpleOpenApiClient, WithAccountItemRequestBuilder>? _account;

    public DNSimpleContactsUtil(IDNSimpleOpenApiClientUtil clientUtil, IConfiguration configuration)
    {
        _clientUtil = clientUtil;
        string accountId = configuration.GetStringStrict("DNSimple:AccountId");
        _accountId = int.TryParse(accountId, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int id)
            ? id
            : (int)new System.ComponentModel.Int32Converter().ConvertFromInvariantString(accountId)!;
    }

    public async ValueTask<Contact> Create(Contact contact, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();

        var requestBody = new ContactCreateRequest
        {
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            Email = contact.Email,
            Address1 = contact.Address1,
            Address2 = contact.Address2,
            City = contact.City,
            StateProvince = contact.StateProvince,
            PostalCode = contact.PostalCode,
            Country = contact.Country,
            Phone = contact.Phone,
            Fax = contact.Fax,
            JobTitle = contact.JobTitle,
            Label = contact.Label,
            OrganizationName = contact.OrganizationName
        };

        CreateContact201Response? response = await GetAccount(client, _accountId).Contacts.PostAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        return GetCreatedContact(response);
    }

    private static Contact GetCreatedContact(CreateContact201Response? response)
    {
        return response?.Data ?? throw new InvalidOperationException("DNSimple returned no contact after creation.");
    }

    public async ValueTask<Contact> Get(int contactId, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();

        GetContact200Response? response = await GetAccount(client, _accountId).Contacts[contactId].GetAsync(cancellationToken: cancellationToken).NoSync();

        return response?.Data ?? throw new InvalidOperationException("DNSimple returned no contact for the requested ID.");
    }

    public async ValueTask<Contact> Update(int contactId, Contact contact, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();

        var requestBody = new ContactUpdateRequest
        {
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            Email = contact.Email,
            Address1 = contact.Address1,
            Address2 = contact.Address2,
            City = contact.City,
            StateProvince = contact.StateProvince,
            PostalCode = contact.PostalCode,
            Country = contact.Country,
            Phone = contact.Phone,
            Fax = contact.Fax,
            JobTitle = contact.JobTitle,
            Label = contact.Label,
            OrganizationName = contact.OrganizationName
        };

        UpdateContact200Response? response = await GetAccount(client, _accountId)
                                                   .Contacts[contactId]
                                                   .PatchAsync(requestBody, cancellationToken: cancellationToken)
                                                   .NoSync();
        return response?.Data ?? throw new InvalidOperationException("DNSimple returned no contact after the update.");
    }

    public async ValueTask Delete(int accountId, int contactId, CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();

        await GetAccount(client, accountId).Contacts[contactId].DeleteAsync(cancellationToken: cancellationToken).NoSync();
    }

    public async ValueTask<Contact[]> List(CancellationToken cancellationToken = default)
    {
        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();

        ListContacts200Response? response = await GetAccount(client, _accountId).Contacts.GetAsync(cancellationToken: cancellationToken).NoSync();
        return response?.Data?.ToArray() ?? [];
    }

    public async ValueTask<Contact> CreateBasic(int accountId, string firstName, string lastName, string email, string address1, string city,
        string stateProvince, string postalCode, string country, string phone, CancellationToken cancellationToken = default)
    {
        var requestBody = new ContactCreateRequest
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Address1 = address1,
            City = city,
            StateProvince = stateProvince,
            PostalCode = postalCode,
            Country = country,
            Phone = phone,
            // Kiota distinguishes explicitly unset fields from omitted fields.
            Address2 = null,
            Fax = null,
            JobTitle = null,
            Label = null,
            OrganizationName = null
        };

        DNSimpleOpenApiClient client = await _clientUtil.Get(cancellationToken).NoSync();
        CreateContact201Response? response = await GetAccount(client, accountId).Contacts.PostAsync(requestBody, cancellationToken: cancellationToken).NoSync();
        return GetCreatedContact(response);
    }

    // Cache only the parent. Each request needs its own mutable path parameters.
    private WithAccountItemRequestBuilder GetAccount(DNSimpleOpenApiClient client, int accountId)
    {
        if (accountId != _accountId)
            return client[accountId];

        var cached = _account;
        if (cached is not null && ReferenceEquals(cached.Item1, client))
            return cached.Item2;

        var builder = client[_accountId];
        _account = Tuple.Create(client, builder);
        return builder;
    }
}
