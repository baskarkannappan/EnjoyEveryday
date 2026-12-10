-- Migration 144: Ensure BranchAdmin (and OrganizationAdmin/Owner) roles have staff.manage in role_permissions
-- Aligns database role_permissions with RoleTemplates.BranchAdminPermissions so Branch Admins can promote teachers.

INSERT INTO permissions (id, name, description)
VALUES (gen_random_uuid(), 'staff.manage', 'Manage branch educators, assignments, and Lead Teacher promotions')
ON CONFLICT (name) DO NOTHING;

INSERT INTO role_permissions (role_id, permission_id)
SELECT r.id, p.id
FROM roles r
CROSS JOIN permissions p
WHERE p.name = 'staff.manage'
  AND r.name IN ('BranchAdmin', 'Branch Admin', 'OrganizationAdmin', 'Organization Admin', 'OrganizationOwner', 'Organization Owner')
ON CONFLICT (role_id, permission_id) DO NOTHING;
