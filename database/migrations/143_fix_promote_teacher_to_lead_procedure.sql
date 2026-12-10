-- Migration 143: Align sp_promote_teacher_to_lead and sp_update_teacher_classrooms as PROCEDUREs
-- Fixes 42883 error caused by Migration 109 recreating them as FUNCTIONs with swapped/extra parameters
-- while UserRepository invokes them via CALL (ExecuteProcedureAsync).

DROP FUNCTION IF EXISTS public.sp_promote_teacher_to_lead(uuid, uuid, uuid, uuid, uuid[], uuid);
DROP FUNCTION IF EXISTS public.sp_promote_teacher_to_lead(uuid, uuid, uuid, uuid, uuid, uuid[]);
DROP PROCEDURE IF EXISTS public.sp_promote_teacher_to_lead(uuid, uuid, uuid, uuid, uuid[], uuid);
DROP PROCEDURE IF EXISTS public.sp_promote_teacher_to_lead(uuid, uuid, uuid, uuid, uuid, uuid[]);

CREATE OR REPLACE PROCEDURE public.sp_promote_teacher_to_lead(
    IN p_tenant_id uuid,
    IN p_organization_id uuid,
    IN p_branch_id uuid,
    IN p_user_id uuid,
    IN p_promoted_by uuid,
    IN p_classroom_ids uuid[]
)
LANGUAGE plpgsql
SECURITY DEFINER
AS $$
DECLARE
    v_canonical_tenant_id uuid;
    v_lead_role_id uuid;
    v_template_role_id uuid;
    v_cid uuid;
    v_classroom_tenant_id uuid;
BEGIN
    -- 1. Resolve canonical tenant_id from organization
    SELECT tenant_id INTO v_canonical_tenant_id FROM organizations WHERE id = p_organization_id;
    IF v_canonical_tenant_id IS NULL THEN
        v_canonical_tenant_id := p_tenant_id;
    END IF;

    -- 2. Ensure active organization membership
    INSERT INTO organization_memberships (user_id, organization_id, tenant_id, status, created_at, updated_at)
    VALUES (p_user_id, p_organization_id, v_canonical_tenant_id, 'Active', NOW(), NOW())
    ON CONFLICT (user_id, organization_id) DO UPDATE
    SET status = 'Active', updated_at = NOW();

    -- 3. Find or ensure LeadTeacher role exists for this tenant
    SELECT id INTO v_lead_role_id
    FROM roles
    WHERE tenant_id = v_canonical_tenant_id AND (name = 'LeadTeacher' OR name = 'Lead Teacher')
    LIMIT 1;

    IF v_lead_role_id IS NULL THEN
        SELECT id INTO v_template_role_id
        FROM roles
        WHERE (name = 'LeadTeacher' OR name = 'Lead Teacher')
        ORDER BY created_at ASC
        LIMIT 1;

        IF v_template_role_id IS NOT NULL THEN
            INSERT INTO roles (id, tenant_id, name, description, role_rank, is_system_role, scope_type, created_at, updated_at)
            SELECT
                gen_random_uuid(),
                v_canonical_tenant_id,
                'LeadTeacher',
                r.description,
                COALESCE(r.role_rank, 4),
                r.is_system_role,
                COALESCE(r.scope_type, 'Organization'),
                NOW(),
                NOW()
            FROM roles r
            WHERE r.id = v_template_role_id
            RETURNING id INTO v_lead_role_id;
        ELSE
            INSERT INTO roles (id, tenant_id, name, description, role_rank, is_system_role, scope_type, created_at, updated_at)
            VALUES (
                gen_random_uuid(),
                v_canonical_tenant_id,
                'LeadTeacher',
                'Lead Teacher coordinating classroom delivery and supporting educators',
                4,
                true,
                'Organization',
                NOW(),
                NOW()
            )
            RETURNING id INTO v_lead_role_id;
        END IF;
    END IF;

    -- 4. Assign Lead Teacher role in user_organization_roles
    INSERT INTO user_organization_roles (id, tenant_id, organization_id, user_id, role_id)
    VALUES (gen_random_uuid(), v_canonical_tenant_id, p_organization_id, p_user_id, v_lead_role_id)
    ON CONFLICT DO NOTHING;

    -- 5. Remove lower/generic educator roles in this organization context
    DELETE FROM user_organization_roles uor
    USING roles r
    WHERE uor.role_id = r.id
      AND uor.user_id = p_user_id
      AND uor.organization_id = p_organization_id
      AND r.name IN ('Teacher', 'DaycareTeacher', 'ClassroomTeacher', 'AssistantTeacher')
      AND uor.role_id <> v_lead_role_id;

    -- 6. Ensure active branch assignment
    INSERT INTO user_branch_assignments (user_id, branch_id, tenant_id, organization_id, assigned_by, created_at)
    VALUES (p_user_id, p_branch_id, v_canonical_tenant_id, p_organization_id, p_promoted_by, NOW())
    ON CONFLICT (user_id, branch_id) DO UPDATE
    SET revoked_at = NULL,
        tenant_id = v_canonical_tenant_id,
        organization_id = p_organization_id,
        assigned_by = COALESCE(p_promoted_by, user_branch_assignments.assigned_by);

    -- 7. Synchronize classroom assignments for this branch:
    DELETE FROM classroom_teachers ct
    USING classrooms c
    WHERE ct.classroom_id = c.id
      AND ct.user_id = p_user_id
      AND c.branch_id = p_branch_id
      AND (p_classroom_ids IS NULL OR NOT (c.id = ANY(p_classroom_ids)));

    -- Add/update all newly selected classrooms with is_primary = TRUE
    IF p_classroom_ids IS NOT NULL AND array_length(p_classroom_ids, 1) > 0 THEN
        FOREACH v_cid IN ARRAY p_classroom_ids
        LOOP
            SELECT tenant_id INTO v_classroom_tenant_id FROM classrooms WHERE id = v_cid;
            IF v_classroom_tenant_id IS NULL THEN
                v_classroom_tenant_id := v_canonical_tenant_id;
            END IF;

            INSERT INTO classroom_teachers (id, tenant_id, classroom_id, user_id, is_primary)
            VALUES (gen_random_uuid(), v_classroom_tenant_id, v_cid, p_user_id, TRUE)
            ON CONFLICT (classroom_id, user_id) DO UPDATE
            SET tenant_id = v_classroom_tenant_id,
                is_primary = TRUE;
        END LOOP;
    END IF;
END;
$$;

DROP FUNCTION IF EXISTS public.sp_update_teacher_classrooms(uuid, uuid, uuid, uuid, uuid[], uuid);
DROP FUNCTION IF EXISTS public.sp_update_teacher_classrooms(uuid, uuid, uuid, uuid, uuid[]);
DROP PROCEDURE IF EXISTS public.sp_update_teacher_classrooms(uuid, uuid, uuid, uuid, uuid[], uuid);
DROP PROCEDURE IF EXISTS public.sp_update_teacher_classrooms(uuid, uuid, uuid, uuid, uuid[]);

CREATE OR REPLACE PROCEDURE public.sp_update_teacher_classrooms(
    IN p_tenant_id uuid,
    IN p_organization_id uuid,
    IN p_branch_id uuid,
    IN p_user_id uuid,
    IN p_classroom_ids uuid[]
)
LANGUAGE plpgsql
SECURITY DEFINER
AS $$
DECLARE
    v_canonical_tenant_id uuid;
    v_cid uuid;
    v_classroom_tenant_id uuid;
    v_is_lead boolean := FALSE;
BEGIN
    SELECT tenant_id INTO v_canonical_tenant_id FROM organizations WHERE id = p_organization_id;
    IF v_canonical_tenant_id IS NULL THEN
        v_canonical_tenant_id := p_tenant_id;
    END IF;

    -- Ensure active membership
    INSERT INTO organization_memberships (user_id, organization_id, tenant_id, status, created_at, updated_at)
    VALUES (p_user_id, p_organization_id, v_canonical_tenant_id, 'Active', NOW(), NOW())
    ON CONFLICT (user_id, organization_id) DO UPDATE
    SET status = 'Active', updated_at = NOW();

    -- Check if user is a Lead Teacher
    SELECT EXISTS (
        SELECT 1 FROM user_organization_roles uor
        JOIN roles r ON uor.role_id = r.id
        WHERE uor.user_id = p_user_id
          AND uor.organization_id = p_organization_id
          AND (r.name = 'LeadTeacher' OR r.name = 'Lead Teacher')
    ) INTO v_is_lead;

    -- Ensure active branch assignment
    INSERT INTO user_branch_assignments (user_id, branch_id, tenant_id, organization_id, created_at)
    VALUES (p_user_id, p_branch_id, v_canonical_tenant_id, p_organization_id, NOW())
    ON CONFLICT (user_id, branch_id) DO UPDATE
    SET revoked_at = NULL,
        tenant_id = v_canonical_tenant_id,
        organization_id = p_organization_id;

    -- Remove classrooms in this branch not in p_classroom_ids
    DELETE FROM classroom_teachers ct
    USING classrooms c
    WHERE ct.classroom_id = c.id
      AND ct.user_id = p_user_id
      AND c.branch_id = p_branch_id
      AND (p_classroom_ids IS NULL OR NOT (c.id = ANY(p_classroom_ids)));

    -- Insert or update selected classrooms
    IF p_classroom_ids IS NOT NULL AND array_length(p_classroom_ids, 1) > 0 THEN
        FOREACH v_cid IN ARRAY p_classroom_ids
        LOOP
            SELECT tenant_id INTO v_classroom_tenant_id FROM classrooms WHERE id = v_cid;
            IF v_classroom_tenant_id IS NULL THEN
                v_classroom_tenant_id := v_canonical_tenant_id;
            END IF;

            INSERT INTO classroom_teachers (id, tenant_id, classroom_id, user_id, is_primary)
            VALUES (gen_random_uuid(), v_classroom_tenant_id, v_cid, p_user_id, v_is_lead)
            ON CONFLICT (classroom_id, user_id) DO UPDATE
            SET tenant_id = v_classroom_tenant_id,
                is_primary = CASE WHEN v_is_lead THEN TRUE ELSE classroom_teachers.is_primary END;
        END LOOP;
    END IF;
END;
$$;
