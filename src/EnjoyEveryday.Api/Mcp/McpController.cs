using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using EnjoyEveryday.Shared.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnjoyEveryday.Api.Mcp;

/// <summary>
/// Model Context Protocol (MCP) Server Endpoint for EnjoyEveryday.
/// Implements standard JSON-RPC 2.0 specification for AI agent tool and resource discovery and execution.
/// </summary>
[ApiController]
[Route("mcp")]
[Authorize]
public class McpController : ControllerBase
{
    private readonly McpToolExecutor _toolExecutor;

    public McpController(McpToolExecutor toolExecutor)
    {
        _toolExecutor = toolExecutor ?? throw new ArgumentNullException(nameof(toolExecutor));
    }

    [HttpPost]
    public async Task<ActionResult<McpRpcResponse>> HandleRpcRequest(
        [FromBody] JsonElement rawBody,
        CancellationToken cancellationToken)
    {
        object? id = null;
        try
        {
            if (rawBody.ValueKind != JsonValueKind.Object)
            {
                return Ok(new McpRpcResponse
                {
                    Error = new McpRpcError { Code = -32600, Message = "Invalid Request: root must be a JSON object" }
                });
            }

            if (rawBody.TryGetProperty("id", out var idProp))
            {
                id = idProp.ValueKind == JsonValueKind.Number ? idProp.GetInt64() : idProp.GetString();
            }

            if (!rawBody.TryGetProperty("method", out var methodProp) || methodProp.GetString() == null)
            {
                return Ok(new McpRpcResponse
                {
                    Id = id,
                    Error = new McpRpcError { Code = -32600, Message = "Method name is required." }
                });
            }

            var method = methodProp.GetString()!;
            var role = User.FindFirstValue(ClaimTypes.Role);
            var tenantStr = User.FindFirstValue("TenantId") ?? User.FindFirstValue("tenant_id");
            if (string.IsNullOrWhiteSpace(role) || !Guid.TryParse(tenantStr, out var tenantId) || tenantId == Guid.Empty)
            {
                return Unauthorized(new McpRpcResponse
                {
                    Id = id,
                    Error = new McpRpcError { Code = -32001, Message = "Unauthorized: Missing tenant or role claim." }
                });
            }

            switch (method.ToLowerInvariant())
            {
                case "ping":
                    return Ok(new McpRpcResponse { Id = id, Result = new { } });

                case "tools/list":
                    var tools = GetAvailableToolsForRole(role);
                    return Ok(new McpRpcResponse
                    {
                        Id = id,
                        Result = new { tools }
                    });

                case "tools/call":
                    if (!rawBody.TryGetProperty("params", out var paramsProp))
                    {
                        return Ok(new McpRpcResponse
                        {
                            Id = id,
                            Error = new McpRpcError { Code = -32602, Message = "Missing 'params' in tool call." }
                        });
                    }

                    if (!paramsProp.TryGetProperty("name", out var toolNameProp))
                    {
                        return Ok(new McpRpcResponse
                        {
                            Id = id,
                            Error = new McpRpcError { Code = -32602, Message = "Missing 'name' in tool call parameters." }
                        });
                    }

                    var toolName = toolNameProp.GetString() ?? "";
                    var args = paramsProp.TryGetProperty("arguments", out var argsProp) ? argsProp : default;

                    var callResult = await _toolExecutor.ExecuteToolAsync(toolName, args, tenantId, role, cancellationToken);
                    return Ok(new McpRpcResponse
                    {
                        Id = id,
                        Result = callResult
                    });

                case "resources/list":
                    return Ok(new McpRpcResponse
                    {
                        Id = id,
                        Result = new
                        {
                            resources = new object[]
                            {
                                new { uri = "enjoyeveryday://classrooms", name = "Classrooms List", mimeType = "application/json" },
                                new { uri = "enjoyeveryday://experiences/catalog", name = "Curriculum Experiences Catalog", mimeType = "application/json" }
                            }
                        }
                    });

                default:
                    return Ok(new McpRpcResponse
                    {
                        Id = id,
                        Error = new McpRpcError { Code = -32601, Message = $"Method '{method}' not found." }
                    });
            }
        }
        catch (Exception ex)
        {
            return Ok(new McpRpcResponse
            {
                Id = id,
                Error = new McpRpcError { Code = -32000, Message = ex.Message }
            });
        }
    }

    [HttpGet("sse")]
    public async Task HandleSseSession(CancellationToken cancellationToken)
    {
        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");

        var endpointUri = $"{Request.Scheme}://{Request.Host}/mcp";
        await Response.WriteAsync($"event: endpoint\ndata: {endpointUri}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);

        // Keep connection open until client closes or cancellation requested
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(15000, cancellationToken);
            await Response.WriteAsync("event: ping\ndata: {}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }

    private static List<McpTool> GetAvailableToolsForRole(string role)
    {
        var canonical = RoleTemplates.Resolve(role);
        var tools = new List<McpTool>();

        if (canonical == RoleTemplates.Parent)
        {
            tools.Add(new McpTool
            {
                Name = "get_child_care_summary",
                Description = "Retrieves verified daily care records (meals, naps, bottles, diaper changes) for the child.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { childId = new { type = "string", format = "uuid" }, date = new { type = "string", format = "date" } },
                    required = new[] { "childId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "send_educator_message",
                Description = "Sends a message from parent to classroom educator.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { childId = new { type = "string", format = "uuid" }, messageText = new { type = "string" } },
                    required = new[] { "childId", "messageText" }
                }
            });
        }

        if (canonical != RoleTemplates.Parent)
        {
            tools.Add(new McpTool
            {
                Name = "list_organizations",
                Description = "Lists all daycare organizations configured in the platform.",
                InputSchema = new { type = "object", properties = new { } }
            });
            tools.Add(new McpTool
            {
                Name = "list_branches",
                Description = "Lists all branches belonging to an organization.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { organizationId = new { type = "string", format = "uuid", description = "Optional organization ID (defaults to dev org)" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "list_classrooms",
                Description = "Lists all classrooms for the daycare tenant with their IDs, branch IDs, capacity, and age groups.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid", description = "Optional branch filter" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "list_teachers",
                Description = "Lists all educators and staff members in the tenant.",
                InputSchema = new { type = "object", properties = new { } }
            });
            tools.Add(new McpTool
            {
                Name = "list_children",
                Description = "Lists enrolled children with their IDs, names, classroom assignment, and status.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { classroomId = new { type = "string", format = "uuid", description = "Optional classroom filter" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_child_profile",
                Description = "Retrieves full child profile details including guardians, allergies, medical alerts, and enrollment status.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { childId = new { type = "string", format = "uuid" } },
                    required = new[] { "childId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_child_care_summary",
                Description = "Retrieves verified daily care records (meals, naps, bottles, diaper changes) for a child.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { childId = new { type = "string", format = "uuid" }, date = new { type = "string", format = "date" } },
                    required = new[] { "childId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_classroom_roster",
                Description = "Returns the active classroom roster, headcounts, check-in status, and medical care plans.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { classroomId = new { type = "string", format = "uuid" } },
                    required = new[] { "classroomId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_emergency_contacts",
                Description = "Lists active emergency contacts for the organization or branch.",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        organizationId = new { type = "string", format = "uuid" },
                        branchId = new { type = "string", format = "uuid" }
                    }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_attendance_summary",
                Description = "Returns organization-wide attendance summary for a given date.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { date = new { type = "string", format = "date" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_branch_attendance_roster",
                Description = "Returns the full check-in/check-out attendance roster for a branch on a date.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid" }, date = new { type = "string", format = "date" } },
                    required = new[] { "branchId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_attendance_alerts",
                Description = "Returns children or classrooms requiring attendance attention for a date.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { date = new { type = "string", format = "date" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "recommend_curriculum_experiences",
                Description = "Searches the catalog and recommends Montessori and experiential activities.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { theme = new { type = "string" }, durationMinutes = new { type = "integer" } },
                    required = new[] { "theme" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_today_activities_feed",
                Description = "Returns scheduled curriculum activities for a date, optionally filtered by branch or classroom.",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        date = new { type = "string", format = "date" },
                        branchId = new { type = "string", format = "uuid" },
                        classroomId = new { type = "string", format = "uuid" }
                    }
                }
            });
            tools.Add(new McpTool
            {
                Name = "list_announcements",
                Description = "Lists active daycare announcements for the organization or branch.",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        organizationId = new { type = "string", format = "uuid" },
                        branchId = new { type = "string", format = "uuid" }
                    }
                }
            });
        }

        if (canonical == RoleTemplates.BranchAdmin || canonical == RoleTemplates.OrganizationAdmin)
        {
            tools.Add(new McpTool
            {
                Name = "get_organization_metrics",
                Description = "Returns high-level organization dashboard metrics (children, classrooms, staff, attendance).",
                InputSchema = new
                {
                    type = "object",
                    properties = new { organizationId = new { type = "string", format = "uuid" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_staff_coverage_and_ratios",
                Description = "Audits educator-to-child ratio compliance and active staff shift coverage.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid" }, date = new { type = "string", format = "date" } },
                    required = new[] { "branchId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_branch_daily_operations_summary",
                Description = "Returns attendance rate, meal counts, absent children, and active alerts for the branch.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid" } },
                    required = new[] { "branchId" }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_admissions_overview",
                Description = "Returns enrollment pipeline stage counts and conversion overview.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "list_admissions_applications",
                Description = "Lists enrollment applications filtered by branch, pipeline stage, or search term.",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        branchId = new { type = "string", format = "uuid" },
                        stage = new { type = "string" },
                        search = new { type = "string" }
                    }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_classroom_vacancies",
                Description = "Returns classroom capacity and open vacancy statistics.",
                InputSchema = new
                {
                    type = "object",
                    properties = new { branchId = new { type = "string", format = "uuid" } }
                }
            });
            tools.Add(new McpTool
            {
                Name = "get_billing_invoices",
                Description = "Lists billing invoices optionally filtered by status (Draft, Issued, Unpaid, Paid) or organizationId.",
                InputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        status = new { type = "string" },
                        organizationId = new { type = "string", format = "uuid" }
                    }
                }
            });
        }

        return tools;
    }
}
