# WARDBREAKER GAME OUTLINE & DEVELOPMENT RULES
## Unity URP 3D - Steamworks SDK Implementation

---

## 🔴 **IMMUTABLE DEVELOPMENT RULES**

### **THESE RULES ARE ABSOLUTE - NO EXCEPTIONS**

1. **90% PLANNING, 10% IMPLEMENTATION**
   - Document every feature completely before coding
   - Map all dependencies and interactions
   - Write expected behaviors and edge cases
   - NO CODE until planning is complete
   - **CRITICAL**: Analyze and plan code changes to ensure compilation and no syntax issues

2. **ONE FEATURE AT A TIME**
   - Complete, test, and validate EACH feature before starting the next
   - Never work on multiple systems simultaneously
   - Each feature must be playable and bug-free before moving on

3. **CONTEXTUAL AWARENESS**
   - Read ALL related scripts before implementing
   - Check existing systems for similar functionality
   - Never recreate existing features
   - Map system dependencies before changes

4. **ISSUE TRACKING & DOCUMENTATION REVIEW**
   - Read and Maintain `ClaudeMarkdown/WARDBREAKER_ISSUES.md` as needed
   - Read and Update 'Wardbreaker_Game_Development.md' methodically as needed
   - **CRITICAL**: During planning phase, read and understand ALL markdown files in `ClaudeMarkdown/` folder
   - Review latest `DEVELOPMENT_PROGRESS_*.md` files for recent changes
   - Document every bug, decision, and architectural choice compactly and concisely appropriately.
   - Check issues file at the beginning of each new CLAUDE session.
   - Update when issues arise

5. **INCREMENTAL DEVELOPMENT**
   - Manual testing before automated testing
   - Visual feedback for every action immediately
   - Polish each feature as implemented

6. **MODULAR ARCHITECTURE**
   - Self-contained systems with clear interfaces
   - No god objects or circular dependencies
   - Component-based design patterns
   - ScriptableObjects for data along with confirming gameplay works

7. **MARKDOWN FILE MAINTENANCE**
   - **CRITICAL**: Update this file after EVERY core progression or development change
   - After each significant implementation or decision, update relevant sections
   - When user mentions updates needed, ALWAYS ask "Are you sure?" before proceeding
   - Track all changes in:
     - Current Development Status section
     - Phase completion checkpoints
     - Issues encountered (reference ClaudeMarkdown/WARDBREAKER_ISSUES.md)
     - New decisions or architectural changes
   - This file is the single source of truth for project state

8. **SUBAGENT DEPLOYMENT** ✅ FULLY OPERATIONAL
   - **ALWAYS REMEMBER**: Deploy appropriate subagents whenever possible
   - Only deploy subagents AFTER completing the 90% planning phase
   - Deploy subagents when they would create a better result than direct implementation
   - Subagents should handle complex, multi-step tasks that require extensive context
   - **CONFIRMED WORKING**: All custom Unity subagents now directly accessible via Task tool
   - **Available Unity-Specific Subagents** (in `.claude/agents/`):
     - `Unity Networking Multiplayer`: Steamworks, Mirror, Netcode, multiplayer architecture
     - `unity-steamworks-multiplayer`: NEW - Specialized Steamworks SDK integration expert
     - `unity-frontend-expert`: UI/UX systems, menus, HUD development
     - `unity-backend-expert`: Save systems, data persistence, server integration
     - `Unity Input System Expert`: Input handling, control schemes, device management
     - `Unity AI Behavior Expert`: Enemy AI, pathfinding, behavior trees
     - `unity-animation-expert`: Animation systems, state machines, procedural animation
     - `unity-asset-pipeline-master`: Asset optimization, import settings, workflow
     - `Unity Audio Composer`: Audio systems, spatial sound, music integration
     - `Unity Build Deployment Expert`: Build pipelines, platform deployment, CI/CD
     - `unity-game-designer`: Game mechanics, balance, progression systems
     - `unity-graphics-renderer`: Rendering, shaders, visual optimization
     - `unity-level-designer`: Level creation, procedural generation, world building
     - `Unity Physics Specialist`: Physics simulation, collision detection, optimization
     - `Unity Profiler Optimizer`: Performance analysis, optimization strategies
     - `unity-qa-testing-expert`: Test frameworks, automated testing, quality assurance
     - `Unity Shader Programmer`: Shader development, visual effects programming
     - `Unity Tools Editor Expert`: Custom editor tools, workflow improvements
     - `Unity VFX Artist`: Particle systems, visual effects, post-processing
     - `platform-integration-specialist`: Platform-specific features, APIs, requirements
   - **Subagent Naming Convention**: Mix of case-sensitive and lowercase-hyphenated names

9. **NETWORKING & STEAM DOCUMENTATION MASTERY** ⚠️ CRITICAL
   - **MANDATORY**: Master and actively reference official documentation when working with networking/Steam
   - **Facepunch Steamworks**: Always consult https://wiki.facepunch.com/steamworks/ for Steam integration
     - Use correct callbacks (OnGameRichPresenceJoinRequested, OnGameLobbyJoinRequested, etc.)
     - Follow official patterns and avoid overly complex implementations
     - Reference specific documentation pages for features being implemented
   - **Mirror Networking**: Always consult https://mirror-networking.gitbook.io/docs for networking
     - Follow Mirror best practices for NetworkBehaviour, NetworkManager, etc.
     - Use proper authority patterns and scene management
     - Reference architecture guides for multiplayer implementations
   - **FizzyFacepunch Transport**: Understand Steam P2P networking integration with Mirror
   - **BEFORE implementing any networking/Steam feature**:
     - Read relevant documentation sections first
     - Understand the correct APIs and callbacks to use
     - Plan implementation based on official examples and patterns
   - **Never guess or assume networking/Steam functionality** - always verify with documentation

10. **CODE EDITING SAFETY RULES** ⚠️ CRITICAL
   - **NEVER use literal \\n strings** in Edit tool - this corrupts files and causes compilation errors
   - **ALWAYS use actual newlines** when editing code, not escaped characters
   - **PLAN AND ANALYZE** every edit before execution to ensure syntax correctness
   - **READ BACK** edited sections to verify no corruption occurred
   - **STOP IMMEDIATELY** if multiple edit failures occur - analyze root cause first
   - If file editing fails repeatedly, use a different approach or ask user for manual fix

11. **MARKDOWN FILE ORGANIZATION**
   - **ALL** documentation markdown files must be stored in `ClaudeMarkdown/` folder
   - **EXCEPTIONS**: 
     - `Wardbreaker_Game_Development_Roadmap.md` stays in root (this file)
     - `README.md` stays in root (GitHub visibility and game progress updates)
   - **MANDATORY**: Any new markdown documentation, guides, reports, or notes MUST be created in `ClaudeMarkdown/`
   - **NAMING CONVENTION**: Use UPPERCASE_WITH_UNDERSCORES for markdown files
   - **PURPOSE**: Keep project root clean and documentation organized
   - When referencing markdown files in code or conversation, use the full path: `ClaudeMarkdown/FILENAME.md`

12. **UNITY COMPILATION ERROR RESOLUTION** ⚠️ CRITICAL
   - **NEVER create workaround solutions** - address the root cause directly
   - **NEVER create simplified or unintended solutions** that compromise functionality
   - **ALWAYS fix the actual issue at hand** with proper C# implementation
   - **BE EXTREMELY CAREFUL** to avoid domino effect problems when making changes
   - **AFTER fixing compilation issues**:
     - Read thoroughly through the modified script to ensure changes are appropriate
     - Review ALL related scripts that may be affected by the changes
     - Verify that changes align with the intended architecture and design patterns
     - Test that no new compilation errors or logical issues were introduced
   - **METHODOLOGY**:
     - Understand the compilation error completely before making changes
     - Identify the proper Unity API, namespace, or pattern to use
     - Make precise, targeted fixes that maintain code quality and intent
     - Validate that the fix doesn't break existing functionality or introduce technical debt

13. **SCRIPTS FOLDER DOCUMENTATION MAINTENANCE** 📁 CRITICAL
   - **MANDATORY**: Update appropriate Scripts folder README.md files when ANY script in that folder is changed, updated, or added
   - **SCOPE**: This applies to all subfolders in `/Assets/Scripts/` hierarchy
   - **TIMING**: Documentation updates must happen immediately after script modifications
   - **CONTENT**: Update descriptions, usage patterns, dependencies, and architectural notes to reflect changes
   - **CONSISTENCY**: Ensure documentation accurately represents current implementation state
   - **CROSS-REFERENCES**: Update related folder documentation when dependencies change
   - **FOLDER ACCESS PROTOCOL**: 
     - When accessing any Scripts subfolder, ALWAYS read the README.md file first to understand current architecture
     - Use the README.md as context for any modifications or additions
     - Update the README.md to reflect any changes made during the session

14. **MANDATORY FEATURE DUPLICATION CHECK** ⚠️ ABSOLUTE CRITICAL
   - **BEFORE implementing ANY feature**, MUST search existing codebase for similar/duplicate functionality
   - **REQUIRED STEPS**:
     - Use Grep tool to search for related method names, classes, and functionality
     - Read related scripts in the same scene/context to understand existing architecture
     - Check SimpleSteamLobby, CustomNetworkManager, and other core systems for existing features
     - Verify no other script already handles the requested functionality
   - **NEVER CREATE DUPLICATE FEATURES** without explicit justification
   - **ALWAYS PREFER** using existing, tested functionality over reimplementation
   - **IF FEATURE EXISTS**: Use existing implementation and create UI bindings to it
   - **IF FEATURE MISSING**: Only then implement new functionality following single-responsibility principles
   - **VIOLATION CONSEQUENCE**: Any duplicate feature implementation violates the modular architecture and must be immediately refactored to use existing systems
   - **ARCHITECTURAL INTEGRITY**: This rule prevents god-objects and maintains the clean separation of concerns achieved through the major architectural overhaul

---

## 🎮 **GAME CONCEPT**

### **Core Identity**
**Wardbreaker** is a top-down action roguelite with MOBA/ARPG elements, featuring:
- Hero-based combat with MOBA-style controls (Right-click move, QWER abilities)
- Alternative WASD movement option with QERC ability bindings
- Roguelite progression through procedural maps
- Seamless single-player and 4-player co-op
- Server-authoritative multiplayer via Mirror Networking Framework
- Deep meta-progression and seasonal content

### **Target Platform**
- **Primary**: Steam (PC)
- **Distribution**: Steamworks SDK exclusive  
- **Multiplayer**: Mirror Networking + Facepunch.Steamworks + FizzyFacePunch Steam Transport
- **Save System**: Local with Steam Cloud backup

---
---

## 🔍 **VALIDATION CHECKPOINTS**

### **Before Writing ANY Code**
- [ ] Feature fully documented
- [ ] Dependencies mapped
- [ ] Existing systems reviewed
- [ ] Test plan created

### **After Each Feature**
- [ ] Manual testing in Singleplayer
- [ ] Manual testing in Host mode
- [ ] Manual testing in Client mode
- [ ] Performance validated (60+ FPS)
- [ ] No compilation errors
- [ ] Issues documented

### **Network Feature Checklist**
- [ ] Works in singleplayer without network code
- [ ] Host can perform action
- [ ] Client can request action
- [ ] All players see results
- [ ] Handles disconnection gracefully
- [ ] Tested with simulated lag

---
## 🔄 **ITERATION PROTOCOL**

When starting a new Claude session or returning to development:

1. **Read this file completely**
2. **Check ClaudeMarkdown/WARDBREAKER_ISSUES.md**
3. **Identify current phase and task**
4. **Review last completed feature**
5. **Continue from checkpoint**
6. **Update this file with any progress made**
7. **Confirm updates with "Are you sure?" when requested**

---

## 🚫 **FORBIDDEN PRACTICES**

1. **NO** implementing multiple features simultaneously
3. **NO** ScriptableObjects before core mechanics proven
4. **NO** automated testing before manual testing
5. **NO** moving to next phase with bugs in current phase
6. **NO** complex abstractions before 3+ concrete examples
7. **NO** committing without explicit user request

---
Remember: **90% Planning, 10% Implementation** - The path to success is incremental, tested progress.
