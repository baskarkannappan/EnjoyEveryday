from fastapi import APIRouter, Depends, HTTPException
import json
import logging
import re
import time
from typing import List, Dict, Any
from app.schemas.requests import IdeaRequest, ImproveRequest, MaterialsRequest, InSessionPivotRequest
from app.schemas.responses import IdeaResponse, ImproveResponse, MaterialsResponse
from app.security.auth import get_tenant_context
from app.security.tenant_context import TenantContext
from app.providers.provider_registry import ai_provider_registry
from app.config import settings
from app.prompts.ideas import IDEAS_INSTRUCTION
from app.prompts.improve import IMPROVE_INSTRUCTION
from app.prompts.materials import MATERIALS_INSTRUCTION
from app.validation.experience_validator import experience_validator
from app.validation.safety_validator import safety_validator
from app.cache.ai_cache import ai_cache

logger = logging.getLogger("EnjoyEveryday.Api.Ideas")
router = APIRouter(tags=["Experience Design"])

def extract_clean_topic(raw_text: str) -> str:
    if not raw_text or not raw_text.strip():
        return "Creative Texture Studio"
    
    clean = raw_text.strip()
    clean = re.sub(r'^(Exploring|The Playful World of|The Playful World Of|The Magic of)\s+', '', clean, flags=re.IGNORECASE)
    clean = re.sub(r':\s*(Creative Tactile Studio|Child-Led Creative Studio|Sensory Touch & Texture Lab|Outdoor Nature Studio|Adventure Studio).*$', '', clean, flags=re.IGNORECASE)
    clean = re.sub(r'\s*(Discovery Adventure)$', '', clean, flags=re.IGNORECASE)
    clean = clean.strip()
    
    words = clean.split()
    if len(words) <= 5 and not any(clean.lower().startswith(p) for p in ["there are", "teacher will", "in a", "kids will"]):
        return clean.title()

    stopwords = {"there", "are", "is", "a", "an", "the", "in", "on", "kids", "will", "predefined", "certain", "place", "places", "of", "and", "to", "for", "with", "they", "new", "experience", "teacher", "ask", "pick", "up"}
    meaningful = [w.strip(".,;:?!") for w in words if w.lower().strip(".,;:?!") not in stopwords]
    if meaningful:
        return " ".join(meaningful[:4]).title()
    return clean.title()

def build_improved_fallback(existing_data: Dict[str, Any], request_context: str) -> Dict[str, Any]:
    base = experience_validator.sanitize_and_validate(existing_data)
    raw_title = base.get("Title") or "Creative Learning Studio"
    core_topic = extract_clean_topic(raw_title)

    req_clean = request_context.strip()
    is_playful = "playful" in req_clean.lower()
    is_choice = "choice" in req_clean.lower()
    is_sensory = "sensory" in req_clean.lower()
    is_outdoor = "outdoor" in req_clean.lower()

    if is_playful:
        new_title = f"The Playful World of {core_topic}"
        new_desc = f"Children embark on an imaginative, playful quest centered on {core_topic.lower()}, turning tactile curiosity into creative storytelling, hands-on construction, and joyful teamwork."
        new_challenge = f"Can we build a miniature play world or friendly creature using our {core_topic.lower()} materials?"
        new_choice = "Children invent their own characters, choose their favorite textures and shapes, and guide the story."
        new_together = "Children connect their individual creations together to form a lively shared fantasy world."
        new_magic = "The sheer delight when their creations interact and tell a story together."
    elif is_choice:
        new_title = f"{core_topic}: Child-Led Creative Studio"
        new_desc = f"An open-ended, child-guided exploration where little learners choose their tools, decide their own pace, and experiment freely with {core_topic.lower()}."
        new_challenge = f"What amazing discoveries can you make today? You decide what to create and how to test it!"
        new_choice = "Children freely select from various tools, molds, colors, and textures, deciding whether to work solo or with peers."
        new_together = "Children observe each other's ideas, trade tools, and offer helpful suggestions."
        new_magic = "A child's independent realization that they solved a challenge using their own unique method."
    elif is_sensory:
        new_title = f"{core_topic}: Sensory Touch & Texture Lab"
        new_desc = f"A rich tactile adventure inviting children to squeeze, roll, imprint, and observe physical transformations through immersive sensory play."
        new_challenge = f"How many different patterns, textures, and sensations can we press into our materials?"
        new_choice = "Children choose between textured rollers, natural stamps, stamps, and sensory tools."
        new_together = "Children share textured impressions and compare how different surfaces feel."
        new_magic = "Discovering an intricate pattern revealed under the magnifying glass or light table."
    elif is_outdoor:
        new_title = f"{core_topic}: Outdoor Nature Studio"
        new_desc = f"Taking creative exploration into the fresh air, blending natural elements with {core_topic.lower()} in sunlight and open space."
        new_challenge = f"Can we combine outdoor treasures (leaves, stones, twigs) with our materials to build a nature garden?"
        new_choice = "Children explore the outdoor perimeter to collect their own organic crafting accents."
        new_together = "Small groups work together on the outdoor work table or lawn."
        new_magic = "Seeing how natural sunlight and botanical textures transform their finished work."
        base["Environment"] = "Outdoor"
    else:
        new_title = f"{core_topic} Discovery Adventure"
        new_desc = f"Children engage in dynamic, hands-on exploration centered on {core_topic.lower()}, tailored to foster {req_clean.lower()}."
        new_challenge = f"How can we explore {core_topic.lower()} in a brand new way today?"
        new_choice = f"Children choose how they incorporate {req_clean.lower()} into their creations."
        new_together = f"Children share materials and collaborate in small groups."
        new_magic = "A wonderful breakthrough when their collaborative idea takes shape."

    exec_guide = base.get("ExecutionGuide", {})
    if not exec_guide.get("Phases"):
        exec_guide["Phases"] = [
            {"Name": "Welcome & Sensory Invitation", "DurationMinutes": 5, "ChildrenDo": f"Touch and explore {core_topic.lower()} with open curiosity", "TeacherDoes": f"Introduces the playful theme with an inviting question"},
            {"Name": "Hands-On Play & Creation", "DurationMinutes": 15, "ChildrenDo": "Shape, build, and invent together in small groups", "TeacherDoes": "Circulates, offering encouragement, playful prompts, and listening closely"},
            {"Name": "Showcase & Circle Sharing", "DurationMinutes": 5, "ChildrenDo": "Proudly display creations and describe what they made", "TeacherDoes": "Leads a gentle reflection and celebration of each child's creativity"}
        ]
        exec_guide["SuggestedDurationMinutes"] = 25
        exec_guide["Watch"] = "Watch for moments of joyful collaboration, fine-motor experimentation, and peer sharing."
        exec_guide["Ask"] = f"What does your creation remind you of? Tell me about what's happening here!"
        exec_guide["Try"] = "Try adding a new texture or combining two pieces to see what happens."

    return experience_validator.sanitize_and_validate({
        "Title": new_title,
        "Description": new_desc,
        "Challenge": new_challenge,
        "Together": new_together,
        "Create": base.get("Create") or f"A collaborative hands-on project exploring {core_topic.lower()}.",
        "ChildChoice": new_choice,
        "MagicMoment": new_magic,
        "Accomplishment": base.get("Accomplishment") or "Sharing their finished creation with pride during group circle time.",
        "Reflection": base.get("Reflection") or f"What was your favorite part of playing with {core_topic.lower()} today?",
        "TeacherGuidance": base.get("TeacherGuidance") or f"Set up materials at child height. Encourage open exploration without rigid right-or-wrong rules.",
        "AgeMin": base.get("AgeMin", 3),
        "AgeMax": base.get("AgeMax", 5),
        "GroupSizeMin": base.get("GroupSizeMin", 2),
        "GroupSizeMax": base.get("GroupSizeMax", 6),
        "Environment": base.get("Environment", "Indoor"),
        "DevelopmentalGoals": base.get("DevelopmentalGoals", ["Fine Motor Skills", "Creative Expression", "Social Cooperation"]),
        "Materials": base.get("Materials") or [core_topic.title(), "Natural texture tools", "Child-safe work trays"],
        "ExecutionGuide": exec_guide
    })

@router.post("/api/ideas", response_model=IdeaResponse)
async def generate_ideas(
    req: IdeaRequest,
    context: TenantContext = Depends(get_tenant_context)
):
    cache_key = ai_cache.generate_key(context.tenant_id, "ideas", req.model_dump())
    cached_ideas = await ai_cache.get(cache_key)
    if cached_ideas is not None:
        return cached_ideas

    start_time = time.time()
    
    # Assemble rich pedagogical context
    context_lines = [f"Learning Theme / Starting Idea: {req.idea.strip()}"]
    if req.ageGroup:
        context_lines.append(f"Target Age Group: {req.ageGroup.strip()}")
    if req.environment:
        context_lines.append(f"Preferred Environment: {req.environment.strip()}")
    if req.focusArea:
        context_lines.append(f"Pedagogical Focus Area: {req.focusArea.strip()}")
    if req.availableMaterials and len(req.availableMaterials) > 0:
        context_lines.append(f"Available Classroom Inventory / Materials to Prioritize: {', '.join(req.availableMaterials[:15])}")
    if req.topExperiences and len(req.topExperiences) > 0:
        context_lines.append("Reference Exemplar Experiences from Center's Library (Adopt similar pedagogical depth and warm tone):")
        for top_exp in req.topExperiences[:3]:
            desc_snip = f" - {top_exp.description[:100]}..." if top_exp.description else ""
            context_lines.append(f"  * {top_exp.title}{desc_snip}")

    prompt = "\n".join(context_lines)
    active_model = getattr(ai_provider_registry.default, "_working_model", None) or settings.DEFAULT_MODEL
    meta = {
        "provider": "GoogleGemini",
        "model": active_model,
        "isFallback": False,
        "executionTimeMs": 0,
        "status": "Connected to Google Gemini"
    }

    try:
        raw_suggestions = await ai_provider_registry.generate_with_failover(
            prompt=prompt,
            system_instruction=IDEAS_INSTRUCTION,
            tenant_context=context,
            temperature=0.6
        )
        elapsed_ms = int((time.time() - start_time) * 1000)
        resolved_model = getattr(ai_provider_registry.default, "_working_model", None) or active_model
        meta["model"] = resolved_model
        meta["executionTimeMs"] = elapsed_ms
        meta["status"] = f"Generated via Google Gemini ({resolved_model}) in {elapsed_ms}ms"
    except Exception as ex:
        elapsed_ms = int((time.time() - start_time) * 1000)
        logger.warning(f"AI generation failed for /api/ideas across all providers: {ex}. Building deterministic safe fallback.")
        meta["provider"] = "DeterministicFallback"
        meta["model"] = "PedagogicalRuleEngine"
        meta["isFallback"] = True
        meta["executionTimeMs"] = elapsed_ms
        meta["status"] = f"Primary AI timed out / failed ({str(ex)[:70]}). Deterministic safe fallback active."
        clean_topic = extract_clean_topic(req.idea)
        raw_suggestions = [
            {
                "Title": f"{clean_topic}: Creative Tactile Studio",
                "Description": f"Children engage in open-ended creative construction and tactile exploration centered on {clean_topic.lower()}, combining colorful patterns, cutouts, and child-safe materials.",
                "Challenge": f"Can we design and build a colorful tactile display inspired by {clean_topic.lower()}?",
                "Together": "Children share building materials and describe what they are making to their peers.",
                "Create": f"A tangible collaborative {clean_topic.lower()} model or collage.",
                "ChildChoice": "Children choose which textures, shapes, and tools they wish to combine.",
                "MagicMoment": "Noticing how different materials join together to form a new creation.",
                "Accomplishment": "Presenting their completed project during reflection circle.",
                "Reflection": f"What was your favorite texture or tool you used while exploring {clean_topic.lower()}?",
                "TeacherGuidance": "Introduce materials at the low table. Encourage children to test how pieces fit together.",
                "Materials": ["Precut shapes & silhouettes", "Colored patterned paper", "Washable craft adhesive", "Wooden craft sticks", "Textured paper scraps"],
                "ExecutionGuide": {
                    "Preparation": ["Cut paper into varied shapes", "Set out trays on low work tables"],
                    "EnvironmentSetup": ["Spacious floor or craft table with accessible trays"],
                    "MaterialSetup": ["Place trays evenly within reach of small groups"],
                    "SuggestedDurationMinutes": 25,
                    "TeacherIntroduction": f"Today we are exploring {clean_topic.lower()}! Look at all these interesting textures we can build with.",
                    "Phases": [
                        {"Name": "Welcome & Material Touch", "DurationMinutes": 5, "ChildrenDo": "Feel materials and select initial pieces", "TeacherDoes": "Demonstrates gentle handling and asks open questions"},
                        {"Name": "Hands-On Creation", "DurationMinutes": 15, "ChildrenDo": "Assemble and combine elements", "TeacherDoes": "Circulates, providing positive reinforcement"},
                        {"Name": "Sharing & Clean-Up", "DurationMinutes": 5, "ChildrenDo": "Place finished crafts on drying rack and tidy up", "TeacherDoes": "Leads a gentle closing transition"}
                    ],
                    "Watch": "Observe hand-eye coordination and peer turn-taking.",
                    "Ask": "How does that piece feel when you touch it?",
                    "Try": "Try connecting two different shapes together.",
                    "Safety": ["Ensure only child-safe non-toxic adhesive is used", "Remind children that materials remain on the table"],
                    "Adaptations": ["Provide larger chunky pieces for developing fine-motor grip"],
                    "Extensions": ["Take photos of finished structures to create a classroom storybook"],
                    "Closing": "Gather on the carpet for a quick proud celebration of everyone's work.",
                    "LittleMomentOpportunity": "Praise a child who noticed an interesting detail in their friend's project."
                }
            }
        ]

    if not isinstance(raw_suggestions, list):
        if isinstance(raw_suggestions, dict) and "suggestions" in raw_suggestions:
            raw_suggestions = raw_suggestions["suggestions"]
        else:
            raw_suggestions = [raw_suggestions]

    target_age_min = 2 if (req.ageGroup and any(w in req.ageGroup.lower() for w in ["toddler", "18", "2 "])) else 3

    validated_suggestions = []
    for item in raw_suggestions:
        if isinstance(item, dict):
            clean_item = experience_validator.sanitize_and_validate(item)
            clean_item = safety_validator.sanitize_and_secure_experience(clean_item, target_age_min=target_age_min)
            validated_suggestions.append(clean_item)

    result = {"suggestions": validated_suggestions, "meta": meta}
    if not meta.get("isFallback"):
        await ai_cache.set(cache_key, result, ttl_seconds=1800)
    return result

@router.post("/api/improve", response_model=ImproveResponse)
async def improve_experience(
    req: ImproveRequest,
    context: TenantContext = Depends(get_tenant_context)
):
    cache_key = ai_cache.generate_key(context.tenant_id, "improve", req.model_dump())
    cached_improvement = await ai_cache.get(cache_key)
    if cached_improvement is not None:
        return cached_improvement

    start_time = time.time()
    compact_dna = json.dumps(req.experienceDna, separators=(',', ':'))
    prompt = f"Improvement Request: {req.requestContext.strip()}\n\nCurrent Experience DNA:\n{compact_dna}"
    meta = {
        "provider": "GoogleGemini",
        "model": "gemini-3.1-flash-lite",
        "isFallback": False,
        "executionTimeMs": 0,
        "status": "Connected to Google Gemini"
    }
    
    try:
        raw_result = await ai_provider_registry.generate_with_failover(
            prompt=prompt,
            system_instruction=IMPROVE_INSTRUCTION,
            tenant_context=context,
            temperature=0.4
        )
        elapsed_ms = int((time.time() - start_time) * 1000)
        meta["executionTimeMs"] = elapsed_ms
        meta["status"] = f"Enhanced via Google Gemini (gemini-3.1-flash-lite) in {elapsed_ms}ms"
        reason = raw_result.get("reason", "Experience enhanced with requested pedagogical adjustments.")
        updated_data = raw_result.get("updatedData", req.experienceDna)
        clean_data = experience_validator.sanitize_and_validate(updated_data)

        # Merge with fallback if any critical fields were missed by model
        if not clean_data.get("Title") or not clean_data.get("Description"):
            fallback = build_improved_fallback(req.experienceDna, req.requestContext)
            for k, v in fallback.items():
                if not clean_data.get(k):
                    clean_data[k] = v

        clean_data = safety_validator.sanitize_and_secure_experience(clean_data, target_age_min=int(clean_data.get("AgeMin", 3)))

        res = {"reason": reason, "updatedData": clean_data, "meta": meta}
        await ai_cache.set(cache_key, res, ttl_seconds=1800)
        return res

    except Exception as ex:
        elapsed_ms = int((time.time() - start_time) * 1000)
        logger.warning(f"AI improvement failed: {ex}. Returning safe grounded fallback.")
        fallback = build_improved_fallback(req.experienceDna, req.requestContext)
        meta["provider"] = "DeterministicFallback"
        meta["model"] = "PedagogicalRuleEngine"
        meta["isFallback"] = True
        meta["executionTimeMs"] = elapsed_ms
        meta["status"] = f"Primary AI timed out / failed ({str(ex)[:70]}). Deterministic safe fallback active."
        return {
            "reason": f"Adapted experience structure to incorporate '{req.requestContext}'.",
            "updatedData": fallback,
            "meta": meta
        }

@router.post("/api/materials", response_model=MaterialsResponse)
async def extract_materials(
    req: MaterialsRequest,
    context: TenantContext = Depends(get_tenant_context)
):
    cache_key = ai_cache.generate_key(context.tenant_id, "materials", req.model_dump())
    cached_mats = await ai_cache.get(cache_key)
    if cached_mats is not None:
        return cached_mats

    existing_mats = req.experienceDna.get("Materials", []) or req.experienceDna.get("materials", [])
    deduped = set()
    for m in existing_mats:
        if isinstance(m, str) and m.strip():
            deduped.add(m.strip().title())

    compact_dna = json.dumps(req.experienceDna, separators=(',', ':'))
    prompt = f"Experience Design:\n{compact_dna}"
    try:
        raw_mats = await ai_provider_registry.generate_with_failover(
            prompt=prompt,
            system_instruction=MATERIALS_INSTRUCTION,
            tenant_context=context,
            temperature=0.2
        )
        if isinstance(raw_mats, list):
            for m in raw_mats:
                if isinstance(m, str) and m.strip():
                    deduped.add(m.strip().title())
    except Exception as ex:
        logger.warning(f"Model material deduction skipped: {ex}. Using deterministic extracted items.")

    final_list = sorted(list(deduped))
    if not final_list:
        final_list = ["Standard classroom learning materials"]

    res = {"materials": final_list}
    await ai_cache.set(cache_key, res, ttl_seconds=1800)
    return res

@router.post("/api/in-session-pivot")
async def generate_in_session_pivot(
    req: InSessionPivotRequest,
    context: TenantContext = Depends(get_tenant_context)
):
    instruction = """You are an agile early childhood classroom co-teacher. 
Given an active classroom activity and an on-the-spot situation (e.g. finished too fast, restless, too hard, or need variation), provide EXACTLY 2 practical, immediate micro-adaptations using ONLY existing materials.
Return JSON format:
{
  "pivots": [
    {
      "situation": "...",
      "adaptationTitle": "Short catchy name",
      "teacherPrompt": "Direct spoken quote teacher says to children",
      "childrenPrompt": "What children physically do",
      "quickTip": "Pedagogical facilitation tip"
    }
  ]
}"""
    prompt = f"Activity: {req.experienceTitle}\nSituation: {req.situation}\nMaterials Available: {req.materials or 'Standard classroom tools'}"
    try:
        raw_result = await ai_provider_registry.generate_with_failover(
            prompt=prompt,
            system_instruction=instruction,
            tenant_context=context,
            temperature=0.3
        )
        if isinstance(raw_result, dict) and "pivots" in raw_result:
            return raw_result
    except Exception as ex:
        logger.warning(f"In-session pivot AI failed: {ex}")

    # Fallback response
    return {
        "pivots": [
            {
                "situation": req.situation,
                "adaptationTitle": "Explorer Variation",
                "teacherPrompt": f"Who can show me a different way to test our {req.experienceTitle.lower()}?",
                "childrenPrompt": "Children experiment with an alternative angle or speed.",
                "quickTip": "Focus on playful curiosity over rigid execution."
            }
        ]
    }
