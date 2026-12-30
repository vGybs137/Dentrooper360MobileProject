using System.Net;
using Clinic.Domain.Enums;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Persistence.Models;
using Clinic.Sync.Common.Constants;
using Clinic.Sync.Common.Helpers;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Engine;

public sealed class CorePushEngineTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CorePushEngineTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task Create_Update_Delete_Title_FollowsUpsertAndSoftDeleteRules()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        var create = await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor" }] } }
            """);
        Assert.Equal(1, DataInt(create.Body, "createdCount"));

        var createAgain = await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "professor" }] } }
            """);
        Assert.Equal(1, DataInt(createAgain.Body, "updatedCount"));
        Assert.Contains("UPDATE_RECORD_ALREADY_EXISTS", CorePushHttp.WarningCodes(createAgain.Body));

        var updateMissing = await Push(customerId, $$"""
            { "titles": { "updated": [{ "core_id": "{{coreId}}-missing", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "nurse" }] } }
            """);
        Assert.Equal(1, DataInt(updateMissing.Body, "createdCount"));
        Assert.Contains("UPDATE_RECORD_DOES_NOT_EXISTS", CorePushHttp.WarningCodes(updateMissing.Body));

        var delete = await Push(customerId, $$"""
            { "titles": { "deleted": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }] } }
            """);
        Assert.Equal(1, DataInt(delete.Body, "deletedCount"));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            var title = db.Titles.Single(item => item.CustomerId == customerId && item.CoreId == coreId);
            Assert.NotNull(title.DeletedAt);
        }

        var recreate = await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor" }] } }
            """);
        Assert.Equal(1, DataInt(recreate.Body, "updatedCount"));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            var title = db.Titles.Single(item => item.CustomerId == customerId && item.CoreId == coreId);
            Assert.Null(title.DeletedAt);
            Assert.Equal("Doctor", title.NameEn);
        }

        var deleteMissing = await Push(customerId, $$"""
            { "titles": { "deleted": [{ "core_id": "{{coreId}}-gone", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }] } }
            """);
        Assert.Equal(0, DataInt(deleteMissing.Body, "deletedCount"));
        Assert.Contains("DELETE_RECORD_DOES_NOT_EXISTS", CorePushHttp.WarningCodes(deleteMissing.Body));
    }

    [Fact]
    public async Task Delete_DoesNotRequireCreateFields()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor" }] } }
            """);

        var (response, body) = await Push(customerId, $$"""
            { "titles": { "deleted": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }] } }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, DataInt(body, "deletedCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task DuplicateCoreIdInSameBatch_KeepsHighestPriorityOperation()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor" }] } }
            """);

        var (_, body) = await Push(customerId, $$"""
            {
              "titles": {
                "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "professor" }],
                "deleted": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }]
              }
            }
            """);

        Assert.Contains("CORE_PUSH_DUPLICATE_CORE_ID", CorePushHttp.WarningCodes(body));
        Assert.Empty(CorePushHttp.ErrorCodes(body));
        Assert.Equal(1, DataInt(body, "deletedCount"));
        Assert.Equal(0, DataInt(body, "createdCount"));
        Assert.Equal(0, DataInt(body, "updatedCount"));
    }

    [Fact]
    public async Task UnknownTable_IsIgnoredWithoutFailingTheBatch()
    {
        var (_, body) = await Push(Guid.NewGuid(), """
            {
              "not_a_table": {
                "created": [{ "core_id": "1", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "x" }]
              }
            }
            """);

        Assert.Equal(0, DataInt(body, "createdCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task NullRow_DoesNotFailTheBatch()
    {
        var (_, body) = await Push(Guid.NewGuid(), """
            {
              "titles": {
                "created": [ null, { "core_id": "keep", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "doctor" } ]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));
        Assert.Contains("CORE_PUSH_SYNC_PAYLOAD_EMPTY", CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Person_CanBeCreatedWithoutOptionalLookups()
    {
        Guid customerId = Guid.NewGuid();
        Guid mobileId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        var (_, body) = await Push(customerId, $$"""
            {
              "persons": {
                "created": [{
                  "mobile_id": "{{mobileId}}",
                  "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "first_name": "ada"
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(body));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var person = db.Persons.Single(item => item.Id == mobileId);
        Assert.Equal(customerId, person.CustomerId);
        Assert.Equal("Ada", person.FirstName);
        Assert.Null(person.GenderId);
        Assert.Null(person.TitleId);
        Assert.Null(person.BloodTypeId);
    }

    [Fact]
    public async Task Person_MissingOptionalLookup_StillPersistsWithWarning()
    {
        Guid customerId = Guid.NewGuid();
        Guid mobileId = Guid.NewGuid();

        var (_, body) = await Push(customerId, $$"""
            {
              "persons": {
                "created": [{
                  "mobile_id": "{{mobileId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "gender_id": "missing-gender",
                  "first_name": "linus"
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));
        Assert.Contains("CORE_PUSH_PERSON_GENDER_NOT_FOUND", CorePushHttp.WarningCodes(body));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Null(db.Persons.Single(item => item.Id == mobileId).GenderId);
    }

    [Fact]
    public async Task Person_ResolvesOptionalLookupsFromSameBatch()
    {
        Guid customerId = Guid.NewGuid();
        Guid mobileId = Guid.NewGuid();
        string genderCoreId = UniqueCoreId();
        string titleCoreId = UniqueCoreId();

        var (_, body) = await Push(customerId, $$"""
            {
              "genders": {
                "created": [{ "core_id": "{{genderCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "female" }]
              },
              "titles": {
                "created": [{ "core_id": "{{titleCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "dr" }]
              },
              "persons": {
                "created": [{
                  "mobile_id": "{{mobileId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "gender_id": "{{genderCoreId}}",
                  "title_id": "{{titleCoreId}}",
                  "first_name": "marie"
                }]
              }
            }
            """);

        Assert.True(DataInt(body, "createdCount") >= 3);
        Assert.DoesNotContain("CORE_PUSH_PERSON_GENDER_NOT_FOUND", CorePushHttp.WarningCodes(body));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var person = db.Persons.Single(item => item.Id == mobileId);
        Assert.Equal(CoreSyncIdHelper.BuildId(customerId, genderCoreId), person.GenderId);
        Assert.Equal(customerId, db.Genders.Single(item => item.CoreId == genderCoreId).CustomerId);
        Assert.Equal(CoreSyncIdHelper.BuildId(customerId, titleCoreId), person.TitleId);
        Assert.Equal(customerId, db.Titles.Single(item => item.CoreId == titleCoreId).CustomerId);
    }

    [Fact]
    public async Task Person_UsesSharedCatalogLookupsForAnyCustomer()
    {
        Guid customerId = Guid.NewGuid();
        Guid mobileId = Guid.NewGuid();
        string genderCoreId = UniqueCoreId();
        string sharedGenderId = CoreSyncIdHelper.BuildId(Guid.Empty, genderCoreId);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.Genders.Add(new Gender
            {
                Id = sharedGenderId,
                CoreId = genderCoreId,
                CustomerId = Guid.Empty,
                NameEn = "Shared",
                CreatedAt = DateTimeOffset.UtcNow,
                LastSyncedAt = DateTimeOffset.UtcNow,
                LastModifiedAt = DateTimeOffset.UtcNow,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            await db.SaveChangesAsync();
        }

        var (_, body) = await Push(customerId, $$"""
            {
              "persons": {
                "created": [{
                  "mobile_id": "{{mobileId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z",
                  "gender_id": "{{genderCoreId}}",
                  "first_name": "shared"
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));
        Assert.DoesNotContain("CORE_PUSH_PERSON_GENDER_NOT_FOUND", CorePushHttp.WarningCodes(body));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Assert.Equal(sharedGenderId, db.Persons.Single(item => item.Id == mobileId).GenderId);
        }
    }

    [Fact]
    public async Task Person_UsesClinicCatalogRowInsteadOfClearingTheReference()
    {
        Guid customerId = Guid.NewGuid();
        Guid mobileId = Guid.NewGuid();
        string genderCoreId = UniqueCoreId();
        string bloodTypeCoreId = UniqueCoreId();
        string titleCoreId = UniqueCoreId();
        string clinicGenderId = CoreSyncIdHelper.BuildId(customerId, genderCoreId);
        string sharedGenderId = CoreSyncIdHelper.BuildId(Guid.Empty, genderCoreId);
        string clinicBloodTypeId = CoreSyncIdHelper.BuildId(customerId, bloodTypeCoreId);
        string clinicTitleId = CoreSyncIdHelper.BuildId(customerId, titleCoreId);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.Genders.Add(CatalogGender(sharedGenderId, genderCoreId, Guid.Empty, "Shared", now));
            db.Genders.Add(CatalogGender(clinicGenderId, genderCoreId, customerId, "Clinic", now));
            db.BloodTypes.Add(new BloodType
            {
                Id = clinicBloodTypeId,
                CoreId = bloodTypeCoreId,
                CustomerId = customerId,
                Name = "AB+",
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            db.Titles.Add(new Title
            {
                Id = clinicTitleId,
                CoreId = titleCoreId,
                CustomerId = customerId,
                NameEn = "Clinic",
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            await db.SaveChangesAsync();
        }

        var (_, body) = await Push(customerId, $$"""
            {
              "persons": {
                "created": [{
                  "mobile_id": "{{mobileId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z",
                  "gender_id": "{{genderCoreId}}",
                  "blood_type_id": "{{bloodTypeCoreId}}",
                  "title_id": "{{titleCoreId}}",
                  "first_name": "clinic"
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));
        Assert.DoesNotContain("CORE_PUSH_PERSON_GENDER_NOT_FOUND", CorePushHttp.WarningCodes(body));
        Assert.DoesNotContain("CORE_PUSH_PERSON_BLOOD_TYPE_NOT_FOUND", CorePushHttp.WarningCodes(body));
        Assert.DoesNotContain("CORE_PUSH_PERSON_TITLE_NOT_FOUND", CorePushHttp.WarningCodes(body));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            var person = db.Persons.Single(item => item.Id == mobileId);
            Assert.Equal(clinicGenderId, person.GenderId);
            Assert.Equal(clinicBloodTypeId, person.BloodTypeId);
            Assert.Equal(clinicTitleId, person.TitleId);
        }
    }

    [Fact]
    public async Task SharedCatalog_IsNotChangedOrDeletedByClinicSync()
    {
        Guid customerId = Guid.NewGuid();
        string genderCoreId = UniqueCoreId();
        string bloodTypeCoreId = UniqueCoreId();
        string titleCoreId = UniqueCoreId();
        string sharedGenderId = CoreSyncIdHelper.BuildId(Guid.Empty, genderCoreId);
        string sharedBloodTypeId = CoreSyncIdHelper.BuildId(Guid.Empty, bloodTypeCoreId);
        string sharedTitleId = CoreSyncIdHelper.BuildId(Guid.Empty, titleCoreId);
        DateTimeOffset now = DateTimeOffset.UtcNow;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            db.Genders.Add(CatalogGender(sharedGenderId, genderCoreId, Guid.Empty, "Shared", now));
            db.BloodTypes.Add(new BloodType
            {
                Id = sharedBloodTypeId,
                CoreId = bloodTypeCoreId,
                CustomerId = Guid.Empty,
                Name = "O+",
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            db.Titles.Add(new Title
            {
                Id = sharedTitleId,
                CoreId = titleCoreId,
                CustomerId = Guid.Empty,
                NameEn = "Shared",
                CreatedAt = now,
                LastSyncedAt = now,
                LastModifiedAt = now,
                CreatedByProviderId = SyncServerScope.ServerId
            });
            await db.SaveChangesAsync();
        }

        await Push(customerId, $$"""
            {
              "genders": {
                "updated": [{ "core_id": "{{genderCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T02:00:00Z", "name_en": "changed" }]
              },
              "blood_types": {
                "updated": [{ "core_id": "{{bloodTypeCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T02:00:00Z", "name": "zz" }]
              },
              "titles": {
                "updated": [{ "core_id": "{{titleCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T02:00:00Z", "name_en": "changed" }]
              }
            }
            """);

        await Push(customerId, $$"""
            {
              "genders": {
                "deleted": [{ "core_id": "{{genderCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T03:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }]
              },
              "blood_types": {
                "deleted": [{ "core_id": "{{bloodTypeCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T03:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }]
              },
              "titles": {
                "deleted": [{ "core_id": "{{titleCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T03:00:00Z", "deleted_at": "2026-01-02T00:00:00Z" }]
              }
            }
            """);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            Gender sharedGender = db.Genders.Single(item => item.Id == sharedGenderId);
            BloodType sharedBloodType = db.BloodTypes.Single(item => item.Id == sharedBloodTypeId);
            Title sharedTitle = db.Titles.Single(item => item.Id == sharedTitleId);
            Assert.Equal("Shared", sharedGender.NameEn);
            Assert.Null(sharedGender.DeletedAt);
            Assert.Equal("O+", sharedBloodType.Name);
            Assert.Null(sharedBloodType.DeletedAt);
            Assert.Equal("Shared", sharedTitle.NameEn);
            Assert.Null(sharedTitle.DeletedAt);

            Assert.NotNull(db.Genders.Single(item => item.CustomerId == customerId && item.CoreId == genderCoreId).DeletedAt);
            Assert.NotNull(db.BloodTypes.Single(item => item.CustomerId == customerId && item.CoreId == bloodTypeCoreId).DeletedAt);
            Assert.NotNull(db.Titles.Single(item => item.CustomerId == customerId && item.CoreId == titleCoreId).DeletedAt);
        }
    }

    private static Gender CatalogGender(
        string id,
        string coreId,
        Guid customerId,
        string nameEn,
        DateTimeOffset now) =>
        new()
        {
            Id = id,
            CoreId = coreId,
            CustomerId = customerId,
            NameEn = nameEn,
            CreatedAt = now,
            LastSyncedAt = now,
            LastModifiedAt = now,
            CreatedByProviderId = SyncServerScope.ServerId
        };

    [Fact]
    public async Task Patient_CurrencyIsOptional_PersonIsRequired()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "first_name": "pat" }]
              }
            }
            """);

        var withoutPerson = await Push(customerId, $$"""
            {
              "patients": {
                "created": [{
                  "mobile_id": "{{Guid.NewGuid()}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{Guid.NewGuid()}}"
                }]
              }
            }
            """);
        Assert.Equal(0, DataInt(withoutPerson.Body, "createdCount"));
        Assert.Contains("CORE_PUSH_PATIENT_PERSON_NOT_FOUND", CorePushHttp.ErrorCodes(withoutPerson.Body));

        var withoutCurrency = await Push(customerId, $$"""
            {
              "patients": {
                "created": [{
                  "mobile_id": "{{patientId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}"
                }]
              }
            }
            """);
        Assert.Equal(1, DataInt(withoutCurrency.Body, "createdCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(withoutCurrency.Body));
    }

    [Fact]
    public async Task Patient_StoresReferralSource()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();

        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "pat" }]
              }
            }
            """);

        var (_, body) = await Push(customerId, $$"""
            {
              "patients": {
                "created": [{
                  "mobile_id": "{{patientId}}",
                  "core_id": "{{UniqueCoreId()}}",
                  "created_at": "2026-01-01T00:00:00Z",
                  "person_id": "{{personId}}",
                  "referral_source": " Instagram "
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var patient = db.Patients.Single(item => item.Id == patientId);
        Assert.Equal("Instagram", patient.ReferralSource);
    }

    [Fact]
    public async Task Provider_RequiresExistingPerson()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        var missingPerson = await Push(customerId, $$"""
            {
              "providers": {
                "created": [{
                  "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "docone",
                  "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                  "role_id": "provider"
                }]
              }
            }
            """);
        Assert.Contains("CORE_PUSH_PROVIDER_PERSON_NOT_FOUND", CorePushHttp.ErrorCodes(missingPerson.Body));

        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "first_name": "doc" }]
              }
            }
            """);

        var created = await Push(customerId, $$"""
            {
              "providers": {
                "created": [{
                  "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "docone",
                  "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                  "role_id": "provider"
                }]
              }
            }
            """);
        Assert.Equal(1, DataInt(created.Body, "createdCount"));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            string stored = db.Providers.Single(item => item.CustomerId == customerId && item.CoreId == providerCoreId).Password;
            Assert.Equal("2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b", stored);
        }
    }

    [Fact]
    public async Task Provider_RejectsNonSha256Password()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "first_name": "doc" }]
              }
            }
            """);

        var invalid = await Push(customerId, $$"""
            {
              "providers": {
                "created": [{
                  "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "docbad",
                  "password": "plaintext-not-allowed",
                  "role_id": "provider"
                }]
              }
            }
            """);
        Assert.Contains("CORE_PUSH_PROVIDER_PASSWORD_INVALID", CorePushHttp.ErrorCodes(invalid.Body));
    }

    [Fact]
    public async Task Provider_ResolvesRoleIdAsEmptyGuidPrefix()
    {
        const string administrators = "00000000-0000-0000-0000-000000000000@ADM";
        const string doctors = "00000000-0000-0000-0000-000000000000@DTR";
        const string lab = "00000000-0000-0000-0000-000000000000@LAB";
        const string manager = "00000000-0000-0000-0000-000000000000@MAN";
        const string secretary = "00000000-0000-0000-0000-000000000000@SEC";
        const string ere = "00000000-0000-0000-0000-000000000000@TRR";

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            SeedRole(db, administrators, "Administrators", "ADMINISTRATORS", MobileSyncScope.FullClinic);
            SeedRole(db, doctors, "Doctors", "DOCTORS", MobileSyncScope.ProviderPanel);
            SeedRole(db, lab, "Lab", "LAB", (MobileSyncScope)3);
            SeedRole(db, manager, "Manager", "MANAGER", MobileSyncScope.FullClinic);
            SeedRole(db, secretary, "Secretary", "SECRETARY", MobileSyncScope.FullClinic);
            SeedRole(db, ere, "ere", "ERE", (MobileSyncScope)3);
            await db.SaveChangesAsync();
        }

        Guid customerId = Guid.NewGuid();
        (Guid PersonId, string CoreId, string Username, string RoleCode, string RoleId)[] providers =
        [
            (Guid.NewGuid(), UniqueCoreId(), "roleadm", "ADM", administrators),
            (Guid.NewGuid(), UniqueCoreId(), "roledtr", "DTR", doctors),
            (Guid.NewGuid(), UniqueCoreId(), "rolelab", "LAB", lab),
            (Guid.NewGuid(), UniqueCoreId(), "roleman", "MAN", manager),
            (Guid.NewGuid(), UniqueCoreId(), "rolesec", "SEC", secretary),
            (Guid.NewGuid(), UniqueCoreId(), "roletrr", "TRR", ere)
        ];

        string persons = string.Join(",\n", providers.Select(provider =>
            $$"""{ "mobile_id": "{{provider.PersonId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "{{provider.Username}}" }"""));

        await Push(customerId, $$"""
            {
              "persons": { "created": [ {{persons}} ] }
            }
            """);

        string createdProviders = string.Join(",\n", providers.Select(provider =>
            $$"""
            {
              "core_id": "{{provider.CoreId}}", "created_at": "2026-01-01T00:00:00Z",
              "person_id": "{{provider.PersonId}}", "username": "{{provider.Username}}",
              "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
              "role_id": "{{provider.RoleCode}}"
            }
            """));

        var created = await Push(customerId, $$"""
            {
              "providers": { "created": [ {{createdProviders}} ] }
            }
            """);

        Assert.Equal(providers.Length, DataInt(created.Body, "createdCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(created.Body));

        using var read = _factory.Services.CreateScope();
        var saved = read.ServiceProvider.GetRequiredService<ClinicDbContext>();
        foreach ((Guid _, string coreId, string _, string _, string roleId) in providers)
        {
            Assert.Equal(roleId, saved.Providers.Single(item => item.CustomerId == customerId && item.CoreId == coreId).RoleId);
        }

        Guid unmatchedPersonId = Guid.NewGuid();
        await Push(customerId, $$"""
            {
              "persons": { "created": [{ "mobile_id": "{{unmatchedPersonId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "first_name": "unmatched" }] }
            }
            """);

        var unmatched = await Push(customerId, $$"""
            {
              "providers": {
                "created": [
                  {
                    "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z",
                    "person_id": "{{unmatchedPersonId}}", "username": "roleseed",
                    "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                    "role_id": "admin"
                  },
                  {
                    "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z",
                    "person_id": "{{unmatchedPersonId}}", "username": "rolename",
                    "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                    "role_id": "ADMINISTRATORS"
                  },
                  {
                    "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z",
                    "person_id": "{{unmatchedPersonId}}", "username": "rolefull",
                    "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                    "role_id": "{{administrators}}"
                  }
                ]
              }
            }
            """);

        Assert.Equal(0, DataInt(unmatched.Body, "createdCount"));
        Assert.NotEmpty(CorePushHttp.ErrorCodes(unmatched.Body));
        Assert.All(
            CorePushHttp.ErrorCodes(unmatched.Body),
            code => Assert.Equal("CORE_PUSH_PROVIDER_ROLE_NOT_FOUND", code));
    }

    private static void SeedRole(ClinicDbContext db, string id, string name, string normalizedName, MobileSyncScope syncScope)
    {
        if (db.LegacyRoles.Any(role => role.Id == id))
            return;

        db.LegacyRoles.Add(new LegacyRole
        {
            Id = id,
            Name = name,
            NormalizedName = normalizedName,
            SyncScope = syncScope
        });
    }

    [Fact]
    public async Task Appointment_AllowsMissingOptionalPatient_RequiresProvider()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid appointmentId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "first_name": "doc" }]
              },
              "providers": {
                "created": [{
                  "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "apptone",
                  "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                  "role_id": "provider"
                }]
              }
            }
            """);

        var missingProvider = await Push(customerId, $$"""
            {
              "appointments": {
                "created": [{
                  "mobile_id": "{{Guid.NewGuid()}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "provider_id": "missing",
                  "subject": "checkup",
                  "start_time": "2026-08-14T08:00:00Z",
                  "end_time": "2026-08-14T08:30:00Z"
                }]
              }
            }
            """);
        Assert.Contains("CORE_PUSH_APPOINTMENT_PROVIDER_NOT_FOUND", CorePushHttp.ErrorCodes(missingProvider.Body));

        var created = await Push(customerId, $$"""
            {
              "appointments": {
                "created": [{
                  "mobile_id": "{{appointmentId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "provider_id": "{{providerCoreId}}",
                  "patient_id": "{{Guid.NewGuid()}}",
                  "subject": "checkup",
                  "start_time": "2026-08-14T08:00:00Z",
                  "end_time": "2026-08-14T08:30:00Z"
                }]
              }
            }
            """);

        Assert.Equal(1, DataInt(created.Body, "createdCount"));
        Assert.Contains("CORE_PUSH_APPOINTMENT_PATIENT_NOT_FOUND", CorePushHttp.WarningCodes(created.Body));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var appointment = db.Appointments.Single(item => item.Id == appointmentId);
        Assert.Null(appointment.PatientId);
        Assert.Equal("New", appointment.Status);
        Assert.Equal("Checkup", appointment.Subject);
    }

    [Fact]
    public async Task CustomerDefaultCurrency_LinksCustomerToCurrency()
    {
        Guid customerId = Guid.NewGuid();
        string currencyCoreId = UniqueCoreId();

        await Push(customerId, $$"""
            { "currencies": { "created": [{ "core_id": "{{currencyCoreId}}", "created_at": "2026-01-01T00:00:00Z", "symbol": "USD" }] } }
            """);

        var (_, body) = await Push(customerId, $$"""
            { "customer_default_currencies": { "created": [{ "created_at": "2026-01-01T00:00:00Z", "currency_id": "{{currencyCoreId}}" }] } }
            """);

        Assert.Equal(1, DataInt(body, "createdCount"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        var defaultCurrency = db.CustomerDefaultCurrencies.Single(item => item.CustomerId == customerId);
        Assert.NotEqual(Guid.Empty, defaultCurrency.Id);
        Assert.Equal(CoreSyncIdHelper.BuildId(customerId, currencyCoreId), defaultCurrency.CurrencyId);
    }

    [Fact]
    public async Task Payment_MissingRequiredCurrency_SkipsTheRow()
    {
        Guid customerId = Guid.NewGuid();
        Guid personId = Guid.NewGuid();
        Guid patientId = Guid.NewGuid();
        string providerCoreId = UniqueCoreId();

        await SeedClinicalGraph(customerId, personId, patientId, providerCoreId);

        var (_, body) = await Push(customerId, $$"""
            {
              "payments": {
                "created": [{
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "provider_id": "{{providerCoreId}}",
                  "patient_id": "{{patientId}}",
                  "type_id": "missing-type",
                  "method_id": "missing-method",
                  "currency_id": "missing-currency",
                  "amount": 1000,
                  "date": "2026-08-14T10:00:00Z"
                }]
              }
            }
            """);

        Assert.Equal(0, DataInt(body, "createdCount"));
        Assert.NotEmpty(CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Flush_ProcessesMoreThan250Rows()
    {
        Guid customerId = Guid.NewGuid();
        string rows = string.Join(",",
            Enumerable.Range(1, 251).Select(index =>
                $$"""{ "core_id": "{{index}}-{{customerId:N}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "title {{index}}" }"""));

        var (_, body) = await Push(customerId, $$"""
            { "titles": { "created": [{{rows}}] } }
            """);

        Assert.Equal(251, DataInt(body, "createdCount"));
        Assert.Empty(CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task Customers_DoNotShareLookupRows()
    {
        string coreId = UniqueCoreId();
        Guid customerA = Guid.NewGuid();
        Guid customerB = Guid.NewGuid();

        await Push(customerA, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "alpha" }] } }
            """);
        await Push(customerB, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "name_en": "beta" }] } }
            """);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
        Assert.Equal("Alpha", db.Titles.Single(item => item.CustomerId == customerA && item.CoreId == coreId).NameEn);
        Assert.Equal("Beta", db.Titles.Single(item => item.CustomerId == customerB && item.CoreId == coreId).NameEn);
    }

    private async Task SeedClinicalGraph(Guid customerId, Guid personId, Guid patientId, string providerCoreId)
    {
        await Push(customerId, $$"""
            {
              "persons": {
                "created": [{ "mobile_id": "{{personId}}", "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z", "first_name": "pat" }]
              },
              "providers": {
                "created": [{
                  "core_id": "{{providerCoreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}",
                  "username": "clinone",
                  "password": "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b",
                  "role_id": "provider"
                }]
              },
              "patients": {
                "created": [{
                  "mobile_id": "{{patientId}}",
                  "core_id": "{{UniqueCoreId()}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "deleted_at": "2026-01-02T00:00:00Z",
                  "person_id": "{{personId}}"
                }]
              }
            }
            """);
    }

    [Fact]
    public async Task Push_SetsLastModifiedAtOnCreateAndUpdate()
    {
        Guid customerId = Guid.NewGuid();
        string coreId = UniqueCoreId();

        await Push(customerId, $$"""
            { "titles": { "created": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T01:00:00Z", "name_en": "doctor" }] } }
            """);

        DateTimeOffset firstModified;

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            var title = db.Titles.Single(item => item.CustomerId == customerId && item.CoreId == coreId);
            firstModified = title.LastModifiedAt;
            Assert.True(firstModified > DateTimeOffset.MinValue);
        }

        await Push(customerId, $$"""
            { "titles": { "updated": [{ "core_id": "{{coreId}}", "created_at": "2026-01-01T00:00:00Z", "updated_at": "2026-01-01T02:00:00Z", "name_en": "professor" }] } }
            """);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            var title = db.Titles.Single(item => item.CustomerId == customerId && item.CoreId == coreId);
            Assert.True(title.LastModifiedAt >= firstModified);
        }
    }

    private async Task<(HttpResponseMessage Response, System.Text.Json.JsonDocument Body)> Push(
        Guid customerId,
        string changesJson)
    {
        return await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), changesJson));
    }

    private static int DataInt(System.Text.Json.JsonDocument body, string property) =>
        CorePushHttp.Data(body).GetProperty(property).GetInt32();

    private static string UniqueCoreId() => Guid.NewGuid().ToString("N")[..12];
}
