-- Migration 147: Organization-scoped AI provider and encrypted API key
-- Ensures each organization stores and reads its own isolated AI API key without sharing across organizations.

ALTER TABLE public.organizations
    ADD COLUMN IF NOT EXISTS encrypted_ai_api_key VARCHAR(1000),
    ADD COLUMN IF NOT EXISTS ai_provider VARCHAR(50) DEFAULT 'GoogleGemini';

CREATE OR REPLACE FUNCTION public.fn_get_organization_ai_settings(p_organization_id uuid)
RETURNS TABLE (
    encrypted_key character varying,
    ai_provider character varying
)
LANGUAGE plpgsql
STABLE
AS $$
BEGIN
    RETURN QUERY
    SELECT
        o.encrypted_ai_api_key,
        COALESCE(o.ai_provider, 'GoogleGemini')::varchar
    FROM public.organizations o
    WHERE o.id = p_organization_id;
END;
$$;

CREATE OR REPLACE PROCEDURE public.sp_set_organization_ai_settings(
    p_organization_id uuid,
    p_encrypted_key character varying,
    p_ai_provider character varying
)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE public.organizations
    SET encrypted_ai_api_key = p_encrypted_key,
        ai_provider = COALESCE(p_ai_provider, 'GoogleGemini'),
        updated_at = NOW()
    WHERE id = p_organization_id;
END;
$$;
