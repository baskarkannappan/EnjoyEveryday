-- Migration 148: Ensure all canonical permissions exist and sync role_permissions across all tenants
-- Fixes missing permissions/role_permissions when tenant roles were created or permissions table was empty.

INSERT INTO permissions (id, name, description)
SELECT gen_random_uuid(), v.name, v.description
FROM (VALUES
    ('platform.configure', 'Configure platform settings'),
    ('tenant.manage', 'Manage tenants'),
    ('platform.plans', 'Manage platform plans'),
    ('platform.health', 'View platform health'),
    ('platform.security.view', 'View platform security events'),
    ('platform.roles.manage', 'Manage platform roles'),
    ('platform.billing.manage', 'Manage platform billing'),
    ('platform.billing.cash_collect', 'Collect platform cash payments'),
    ('platform.warehouse.manage', 'Manage platform warehouse'),
    ('platform.marketplace.operations', 'Manage platform marketplace operations'),
    ('platform.support.access', 'Platform support access'),
    ('materials.view', 'View classroom materials'),
    ('materials.order', 'Order classroom materials'),
    ('organization.manage', 'Manage organization settings'),
    ('billing.view', 'View organization billing'),
    ('branch.manage', 'Manage branches'),
    ('classroom.manage', 'Manage classrooms'),
    ('user.manage', 'Manage users'),
    ('staff.manage', 'Manage branch educators, assignments, and Lead Teacher promotions'),
    ('role.assign', 'Assign roles'),
    ('staff.hr.view', 'View staff HR records'),
    ('audit.view', 'View audit logs'),
    ('child.view', 'View children'),
    ('child.manage', 'Manage children'),
    ('child.enrollment.manage', 'Manage child enrollment'),
    ('family.manage', 'Manage families'),
    ('family.verify', 'Verify family relationships'),
    ('family.view', 'View family portal'),
    ('experience.view', 'View experiences'),
    ('experience.create', 'Create experiences'),
    ('experience.approve', 'Approve experiences'),
    ('experience.schedule', 'Schedule experiences'),
    ('experience.plan.submit', 'Submit experience plans'),
    ('experience.plan.approve', 'Approve experience plans'),
    ('experience.execute', 'Execute experiences'),
    ('child.observe', 'Observe children'),
    ('observation.approve', 'Approve observations'),
    ('journey.view.internal', 'View internal child journey'),
    ('journey.publish', 'Publish child journey moments'),
    ('ai.use', 'Use AI features'),
    ('attendance.view', 'View attendance'),
    ('attendance.record', 'Record attendance'),
    ('attendance.correct', 'Correct attendance'),
    ('attendance.approve', 'Approve attendance'),
    ('attendance.pickup.verify', 'Verify child pickup'),
    ('care.record', 'Record daily care'),
    ('care.view', 'View daily care'),
    ('care.plan.manage', 'Manage care plans'),
    ('care.handover', 'Manage shift handovers'),
    ('staff.roster.view', 'View staff roster'),
    ('staff.leave.manage', 'Manage staff leave'),
    ('care.sensitive.manage', 'Manage sensitive care records'),
    ('safety.manage', 'Manage safety'),
    ('safety.map.manage', 'Manage safety maps'),
    ('safety.map.publish', 'Publish safety maps'),
    ('safety.map.view', 'View safety maps'),
    ('emergency.contacts.manage', 'Manage emergency contacts'),
    ('safety.report', 'Report safety incidents'),
    ('consent.manage', 'Manage consent forms'),
    ('consent.issue', 'Issue consent requests'),
    ('consent.review', 'Review consent responses'),
    ('consent.view', 'View consent forms'),
    ('event.create', 'Create events'),
    ('event.manage', 'Manage events'),
    ('event.approved', 'Approve events'),
    ('event.published', 'Publish events'),
    ('event.cancelled', 'Cancel events'),
    ('comms.draft', 'Draft communications'),
    ('comms.send', 'Send communications'),
    ('comms.approve', 'Approve communications'),
    ('comms.view', 'View communications'),
    ('insights.org.view', 'View organization insights'),
    ('insights.branch.view', 'View branch insights'),
    ('insights.classroom.view', 'View classroom insights'),
    ('insights.org.generate', 'Generate organization insights'),
    ('export.org', 'Export organization reports'),
    ('export.child', 'Export child reports')
) AS v(name, description)
ON CONFLICT (name) DO NOTHING;

-- Sync role_permissions from enjoy_role_template() for all existing roles (additive, non-destructive)
INSERT INTO role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM enjoy_role_template() t
JOIN roles r ON r.name = t.role_name
JOIN permissions p ON p.name = t.permission_name
ON CONFLICT DO NOTHING;

-- Ensure LeadTeacher roles have all LeadTeacher operational permissions
INSERT INTO role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM roles r
JOIN permissions p ON p.name IN (
    'ai.use', 'attendance.record', 'attendance.view', 'care.record', 'care.view',
    'child.observe', 'child.view', 'comms.draft', 'comms.view', 'consent.view',
    'experience.execute', 'experience.plan.submit', 'experience.schedule', 'experience.view',
    'safety.map.view', 'safety.report', 'materials.view', 'care.handover',
    'care.plan.manage', 'experience.plan.approve', 'observation.approve', 'staff.roster.view'
)
WHERE r.name = 'LeadTeacher'
ON CONFLICT DO NOTHING;

-- Ensure operational/staff/materials permissions added after 044 are present on BranchAdmin & Org Admin/Owner
INSERT INTO role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM roles r
JOIN permissions p ON p.name IN (
    'staff.manage', 'materials.view', 'materials.order', 'staff.roster.view',
    'staff.leave.manage', 'care.handover', 'attendance.pickup.verify'
)
WHERE r.name IN ('BranchAdmin', 'OrganizationAdmin', 'OrganizationOwner')
ON CONFLICT DO NOTHING;

INSERT INTO role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM roles r
JOIN permissions p ON p.name = 'billing.view'
WHERE r.name IN ('OrganizationAdmin', 'OrganizationOwner')
ON CONFLICT DO NOTHING;
