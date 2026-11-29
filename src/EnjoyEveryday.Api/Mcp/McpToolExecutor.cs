using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Application.Services;
using EnjoyEveryday.Domain.Entities;
using EnjoyEveryday.Domain.Repositories;

namespace EnjoyEveryday.Api.Mcp;

/// <summary>
/// Executes MCP tool requests using EnjoyEveryday application and domain services.
/// </summary>
public class McpToolExecutor
{
    private static readonly Guid DefaultDevOrgId = Guid.Parse("20000000-0000-0000-0000-000000000001");

    private readonly IChildDailyCareService _dailyCareService;
    private readonly IClassroomCommunicationService _communicationService;
    private readonly ExperienceService _experienceService;
    private readonly IStaffRosterService _rosterService;
    private readonly IDaycareOperationsBoardService _operationsBoardService;
    private readonly IChildRepository _childRepo;
    private readonly IClassroomRepository _classroomRepo;
    private readonly OrganizationService _organizationService;
    private readonly BranchService _branchService;
    private readonly ITeacherService _teacherService;
    private readonly DashboardService _dashboardService;
    private readonly IAttendanceService _attendanceService;
    private readonly IPlannerService _plannerService;
    private readonly IEmergencyContactService _emergencyContactService;
    private readonly IDaycareAnnouncementService _announcementService;
    private readonly IEnrollmentPipelineService _enrollmentPipelineService;
    private readonly IBillingService _billingService;

    public McpToolExecutor(
        IChildDailyCareService dailyCareService,
        IClassroomCommunicationService communicationService,
        ExperienceService experienceService,
        IStaffRosterService rosterService,
        IDaycareOperationsBoardService operationsBoardService,
        IChildRepository childRepo,
        IClassroomRepository classroomRepo,
        OrganizationService organizationService,
        BranchService branchService,
        ITeacherService teacherService,
        DashboardService dashboardService,
        IAttendanceService attendanceService,
        IPlannerService plannerService,
        IEmergencyContactService emergencyContactService,
        IDaycareAnnouncementService announcementService,
        IEnrollmentPipelineService enrollmentPipelineService,
        IBillingService billingService)
    {
        _dailyCareService = dailyCareService;
        _communicationService = communicationService;
        _experienceService = experienceService;
        _rosterService = rosterService;
        _operationsBoardService = operationsBoardService;
        _childRepo = childRepo;
        _classroomRepo = classroomRepo;
        _organizationService = organizationService;
        _branchService = branchService;
        _teacherService = teacherService;
        _dashboardService = dashboardService;
        _attendanceService = attendanceService;
        _plannerService = plannerService;
        _emergencyContactService = emergencyContactService;
        _announcementService = announcementService;
        _enrollmentPipelineService = enrollmentPipelineService;
        _billingService = billingService;
    }

    public async Task<McpCallResult> ExecuteToolAsync(
        string toolName,
        JsonElement arguments,
        Guid tenantId,
        string role,
        CancellationToken cancellationToken)
    {
        try
        {
            switch (toolName.ToLowerInvariant())
            {
                case "list_organizations":
                {
                    var orgs = (await _organizationService.GetOrganizationsAsync(false, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        count = orgs.Count,
                        organizations = orgs.Select(o => new
                        {
                            id = o.Id,
                            name = o.Name,
                            location = o.Location,
                            isActive = o.IsActive
                        })
                    });
                }

                case "list_branches":
                {
                    var orgId = GetOptionalGuid(arguments, "organizationId") ?? DefaultDevOrgId;
                    var branches = (await _branchService.GetBranchesAsync(orgId, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        organizationId = orgId,
                        count = branches.Count,
                        branches = branches.Select(b => new
                        {
                            id = b.Id,
                            name = b.Name,
                            location = b.Location,
                            isActive = b.IsActive
                        })
                    });
                }

                case "list_teachers":
                {
                    var teachers = (await _teacherService.GetAllTeachersAsync(tenantId, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        count = teachers.Count,
                        teachers = teachers.Select(t => new
                        {
                            id = t.Id,
                            userId = t.UserId,
                            employeeNumber = t.EmployeeNumber,
                            name = t.FullName,
                            displayName = t.DisplayName,
                            status = t.Status
                        })
                    });
                }

                case "get_organization_metrics":
                {
                    var orgId = GetOptionalGuid(arguments, "organizationId") ?? DefaultDevOrgId;
                    var metrics = await _dashboardService.GetOrganizationMetricsAsync(orgId, cancellationToken);
                    return CreateSuccessResult(metrics);
                }

                case "list_classrooms":
                {
                    var branchIdFilter = GetOptionalGuid(arguments, "branchId");
                    var classrooms = branchIdFilter.HasValue
                        ? await _classroomRepo.GetByBranchIdAsync(tenantId, branchIdFilter.Value, cancellationToken)
                        : await _classroomRepo.GetAllAsync(tenantId, cancellationToken);

                    var active = classrooms.Where(c => c.IsActive).ToList();
                    return CreateSuccessResult(new
                    {
                        count = active.Count,
                        classrooms = active.Select(c => new
                        {
                            id = c.Id,
                            name = c.Name,
                            branchId = c.BranchId,
                            capacity = c.Capacity,
                            ageGroup = c.AgeGroup
                        })
                    });
                }

                case "list_children":
                {
                    var classroomIdFilter = GetOptionalGuid(arguments, "classroomId");
                    var children = classroomIdFilter.HasValue
                        ? await _childRepo.GetByClassroomIdAsync(tenantId, classroomIdFilter.Value, cancellationToken)
                        : await _childRepo.GetAllAsync(tenantId, cancellationToken);

                    var list = children.ToList();
                    return CreateSuccessResult(new
                    {
                        count = list.Count,
                        children = list.Select(c => new
                        {
                            id = c.Id,
                            name = c.FullName,
                            classroomId = c.ClassroomId,
                            dateOfBirth = c.DateOfBirth?.ToString("yyyy-MM-dd"),
                            enrollmentStatus = c.EnrollmentStatus,
                            isActive = c.IsActive
                        })
                    });
                }

                case "get_child_profile":
                {
                    var childId = GetOptionalGuid(arguments, "childId");
                    if (!childId.HasValue)
                    {
                        return CreateErrorResult("Argument 'childId' (UUID) is required.");
                    }

                    var child = await _childRepo.GetByIdAsync(tenantId, childId.Value, cancellationToken);
                    if (child == null)
                    {
                        return CreateErrorResult($"Child with ID {childId.Value} was not found.");
                    }

                    var guardians = (await _childRepo.GetChildGuardiansAsync(tenantId, childId.Value, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        child,
                        guardians
                    });
                }

                case "get_emergency_contacts":
                {
                    var orgId = GetOptionalGuid(arguments, "organizationId");
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var contacts = (await _emergencyContactService.GetContactsAsync(orgId, branchId, activeOnly: true, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        count = contacts.Count,
                        contacts
                    });
                }

                case "get_attendance_summary":
                {
                    var date = GetOptionalDate(arguments, "date") ?? DateTime.Today;
                    var summary = await _attendanceService.GetOrganizationSummaryAsync(date);
                    return CreateSuccessResult(new
                    {
                        date = date.ToString("yyyy-MM-dd"),
                        summary
                    });
                }

                case "get_branch_attendance_roster":
                {
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    if (!branchId.HasValue)
                    {
                        return CreateErrorResult("Argument 'branchId' (UUID) is required.");
                    }

                    var date = GetOptionalDate(arguments, "date") ?? DateTime.Today;
                    var roster = await _attendanceService.GetBranchAttendanceRosterAsync(branchId.Value, date, cancellationToken);
                    return CreateSuccessResult(roster);
                }

                case "get_attendance_alerts":
                {
                    var date = GetOptionalDate(arguments, "date") ?? DateTime.Today;
                    var alerts = (await _attendanceService.GetAttendanceNeedsAttentionAsync(date, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        date = date.ToString("yyyy-MM-dd"),
                        count = alerts.Count,
                        alerts
                    });
                }

                case "get_today_activities_feed":
                {
                    var date = DateOnly.FromDateTime(GetOptionalDate(arguments, "date") ?? DateTime.Today);
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var classroomId = GetOptionalGuid(arguments, "classroomId");
                    var feed = await _plannerService.GetTodayActivitiesFeedAsync(date, branchId, classroomId, cancellationToken);
                    return CreateSuccessResult(feed);
                }

                case "list_announcements":
                {
                    var orgId = GetOptionalGuid(arguments, "organizationId");
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var announcements = (await _announcementService.GetAnnouncementsAsync(tenantId, orgId, branchId, activeOnly: true, limit: 20, cancellationToken)).ToList();
                    return CreateSuccessResult(new
                    {
                        count = announcements.Count,
                        announcements
                    });
                }

                case "get_admissions_overview":
                {
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var overview = await _enrollmentPipelineService.GetPipelineOverviewAsync(branchId, cancellationToken);
                    return CreateSuccessResult(overview);
                }

                case "list_admissions_applications":
                {
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var stage = GetOptionalString(arguments, "stage");
                    var search = GetOptionalString(arguments, "search");
                    var apps = await _enrollmentPipelineService.GetApplicationsAsync(branchId, stage, search, cancellationToken);
                    return CreateSuccessResult(new
                    {
                        count = apps.Count,
                        applications = apps
                    });
                }

                case "get_classroom_vacancies":
                {
                    var branchId = GetOptionalGuid(arguments, "branchId");
                    var vacancies = await _enrollmentPipelineService.GetClassroomVacanciesAsync(branchId, cancellationToken);
                    return CreateSuccessResult(new
                    {
                        count = vacancies.Count,
                        vacancies
                    });
                }

                case "get_billing_invoices":
                {
                    var orgId = GetOptionalGuid(arguments, "organizationId");
                    var statusStr = GetOptionalString(arguments, "status");
                    InvoiceStatus? status = Enum.TryParse<InvoiceStatus>(statusStr, true, out var parsed) ? parsed : null;
                    var invoices = await _billingService.GetAllInvoicesAsync(status, orgId, cancellationToken);
                    return CreateSuccessResult(new
                    {
                        count = invoices.Count,
                        invoices
                    });
                }

                case "get_child_care_summary":
                {
                    if (!arguments.TryGetProperty("childId", out var childIdProp) || !Guid.TryParse(childIdProp.GetString(), out var childId))
                    {
                        return CreateErrorResult("Argument 'childId' (UUID) is required.");
                    }

                    var child = await _childRepo.GetByIdAsync(tenantId, childId, cancellationToken);
                    if (child == null)
                    {
                        return CreateErrorResult($"Child with ID {childId} was not found.");
                    }

                    var date = DateOnly.FromDateTime(DateTime.Today);
                    if (arguments.TryGetProperty("date", out var dateProp) && DateOnly.TryParse(dateProp.GetString(), out var parsedDate))
                    {
                        date = parsedDate;
                    }

                    var package = await _dailyCareService.GetChildCarePackageAsync(childId, date, cancellationToken);

                    return CreateSuccessResult(new
                    {
                        childId = child.Id,
                        childName = child.FullName,
                        date = date.ToString("yyyy-MM-dd"),
                        timelineEventsCount = package?.ChildTimeline?.Count ?? 0,
                        events = package?.ChildTimeline ?? new()
                    });
                }

                case "send_educator_message":
                {
                    if (!arguments.TryGetProperty("childId", out var childIdProp) || !Guid.TryParse(childIdProp.GetString(), out var childId))
                    {
                        return CreateErrorResult("Argument 'childId' (UUID) is required.");
                    }
                    if (!arguments.TryGetProperty("messageText", out var textProp) || string.IsNullOrWhiteSpace(textProp.GetString()))
                    {
                        return CreateErrorResult("Argument 'messageText' is required.");
                    }

                    var sent = await _communicationService.SendEducatorMessageAsync(
                        childId,
                        textProp.GetString()!,
                        null,
                        cancellationToken);

                    return CreateSuccessResult(new
                    {
                        status = "Sent",
                        messageId = sent.Id,
                        sender = sent.SenderName,
                        timestamp = sent.Timestamp,
                        text = sent.Content
                    });
                }

                case "get_classroom_roster":
                {
                    if (!arguments.TryGetProperty("classroomId", out var classIdProp) || !Guid.TryParse(classIdProp.GetString(), out var classroomId))
                    {
                        return CreateErrorResult("Argument 'classroomId' (UUID) is required.");
                    }

                    var classroom = await _classroomRepo.GetByIdAsync(tenantId, classroomId, cancellationToken);
                    if (classroom == null)
                    {
                        return CreateErrorResult($"Classroom {classroomId} was not found.");
                    }

                    var children = (await _childRepo.GetByClassroomIdAsync(tenantId, classroomId, cancellationToken)).ToList();

                    return CreateSuccessResult(new
                    {
                        classroomId = classroom.Id,
                        classroomName = classroom.Name,
                        capacity = classroom.Capacity,
                        enrolledCount = children.Count,
                        roster = children.ConvertAll(c => new
                        {
                            id = c.Id,
                            name = c.FullName,
                            dateOfBirth = c.DateOfBirth?.ToString("yyyy-MM-dd"),
                            enrollmentStatus = c.EnrollmentStatus,
                            isActive = c.IsActive
                        })
                    });
                }

                case "recommend_curriculum_experiences":
                {
                    var theme = arguments.TryGetProperty("theme", out var tProp) ? tProp.GetString() ?? "Creative Exploration" : "Creative Exploration";
                    var catalog = (await _experienceService.GetCatalogAsync(cancellationToken: cancellationToken)).ToList();

                    return CreateSuccessResult(new
                    {
                        requestedTheme = theme,
                        catalogCount = catalog.Count,
                        recommendations = catalog.Take(5).Select(c => new
                        {
                            id = c.Id,
                            title = c.Title,
                            description = c.Description,
                            type = c.ExperienceType,
                            duration = c.Duration,
                            environment = c.Environment
                        })
                    });
                }

                case "get_staff_coverage_and_ratios":
                {
                    if (!arguments.TryGetProperty("branchId", out var branchIdProp) || !Guid.TryParse(branchIdProp.GetString(), out var branchId))
                    {
                        return CreateErrorResult("Argument 'branchId' (UUID) is required.");
                    }

                    var date = arguments.TryGetProperty("date", out var dProp) && DateTime.TryParse(dProp.GetString(), out var parsedDate)
                        ? parsedDate
                        : DateTime.Today;

                    var overview = await _rosterService.GetRosterOverviewAsync(branchId, date, cancellationToken);

                    return CreateSuccessResult(new
                    {
                        branchId = branchId,
                        date = date.ToString("yyyy-MM-dd"),
                        overview = overview
                    });
                }

                case "get_branch_daily_operations_summary":
                {
                    if (!arguments.TryGetProperty("branchId", out var branchIdProp) || !Guid.TryParse(branchIdProp.GetString(), out var branchId))
                    {
                        return CreateErrorResult("Argument 'branchId' (UUID) is required.");
                    }

                    var board = await _operationsBoardService.GetOperationsBoardAsync(new OperationsBoardFilter
                    {
                        BranchId = branchId,
                        Date = DateTime.Today
                    }, cancellationToken);

                    return CreateSuccessResult(new
                    {
                        branchId = branchId,
                        date = DateTime.Today.ToString("yyyy-MM-dd"),
                        expectedChildren = board.ExpectedChildrenCount,
                        checkedInChildren = board.CheckedInChildrenCount,
                        presentStaff = board.PresentStaffCount,
                        missingCareRecords = board.MissingCareRecordsCount,
                        alertsCount = board.Alerts.Count
                    });
                }

                default:
                    return CreateErrorResult($"Tool '{toolName}' is not recognized or not available for your role.");
            }
        }
        catch (Exception ex)
        {
            return CreateErrorResult($"Execution failed: {ex.Message}");
        }
    }

    private static Guid? GetOptionalGuid(JsonElement arguments, string name)
    {
        if (arguments.ValueKind == JsonValueKind.Object &&
            arguments.TryGetProperty(name, out var prop) &&
            Guid.TryParse(prop.GetString(), out var parsed))
        {
            return parsed;
        }
        return null;
    }

    private static DateTime? GetOptionalDate(JsonElement arguments, string name)
    {
        if (arguments.ValueKind == JsonValueKind.Object &&
            arguments.TryGetProperty(name, out var prop) &&
            DateTime.TryParse(prop.GetString(), out var parsed))
        {
            return parsed;
        }
        return null;
    }

    private static string? GetOptionalString(JsonElement arguments, string name)
    {
        if (arguments.ValueKind == JsonValueKind.Object &&
            arguments.TryGetProperty(name, out var prop) &&
            prop.ValueKind == JsonValueKind.String)
        {
            var val = prop.GetString();
            return string.IsNullOrWhiteSpace(val) ? null : val.Trim();
        }
        return null;
    }

    private static McpCallResult CreateSuccessResult(object data)
    {
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        return new McpCallResult
        {
            IsError = false,
            Content = new List<McpContentItem>
            {
                new() { Type = "text", Text = json }
            }
        };
    }

    private static McpCallResult CreateErrorResult(string message)
    {
        return new McpCallResult
        {
            IsError = true,
            Content = new List<McpContentItem>
            {
                new() { Type = "text", Text = message }
            }
        };
    }
}
