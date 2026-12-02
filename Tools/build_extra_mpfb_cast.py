"""
Sculpts & exports 7 additional full-detail MPFB2 3D Characters in Blender 5.3 (100% CC0):
  - 3 New Customer Builds (all 6 animations: Walk_Natural, Seated_Idle, Seated_Chatting, Happy_Cheer, Waving, Angry_Rowdy):
      1. Customer_MPFB_YoungSlim.fbx     — Lean 20s startup founder / promoter, turtleneck + slim blazer, textured hair
      2. Customer_MPFB_HeavyBoss.fbx     — Broad imposing syndicate VIP / foreman, double-breasted dark suit, slicked hair
      3. Customer_MPFB_TiredRumpled.fbx  — Slumped overworked salaryman, rumpled grey suit, loosened tie, messy hair
  - 4 Fixed-Outfit Non-Platinum Recruit Archetype Builds (all 9 animations including ALL 6 physical 3D Hand Signals):
      4. Recruit_CuteMini.fbx            — Flared mini cocktail dress + bob hair (Bronze/Cute recruits)
      5. Recruit_ClassicWrap.fbx         — Knee-length wrap gown + shoulder waves (Silver/Talk recruits)
      6. Recruit_KimonoGown.fbx          — Kimono-sash evening gown + high chignon updo (Traditional/Beauty recruits)
      7. Recruit_LuxuryCouture.fbx       — Floor-length couture gown + gold necklace + swept waves (Gold tier recruits)
"""
import os
import sys

# Reuse our clean MPFB2 builder helpers directly from Tools/build_mpfb_characters.py!
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_mpfb_characters as mpfb_base


def main():
    # 3 Additional Distinct Customer Silhouettes (bringing total to 6 unique 3D Customer builds!)
    mpfb_base.build_customer_variant(
        "Customer_MPFB_YoungSlim.fbx",
        age=0.36, weight=0.34, muscle=0.40,
        hair_style="pompadour", hair_col=(0.06, 0.04, 0.03),
        suit_col=(0.08, 0.14, 0.24), tie_col=(0.12, 0.12, 0.14),
        skin_col=(0.83, 0.65, 0.54), open_collar=True
    )
    mpfb_base.build_customer_variant(
        "Customer_MPFB_HeavyBoss.fbx",
        age=0.68, weight=0.82, muscle=0.72,
        hair_style="business", hair_col=(0.05, 0.05, 0.05),
        suit_col=(0.07, 0.07, 0.09), tie_col=(0.68, 0.10, 0.14),
        skin_col=(0.76, 0.56, 0.44), open_collar=False
    )
    mpfb_base.build_customer_variant(
        "Customer_MPFB_TiredRumpled.fbx",
        age=0.58, weight=0.46, muscle=0.32,
        hair_style="business", hair_col=(0.09, 0.08, 0.07),
        suit_col=(0.24, 0.24, 0.26), tie_col=(0.18, 0.22, 0.36),
        skin_col=(0.78, 0.62, 0.52), open_collar=False
    )

    # 4 Distinct Fixed-Outfit Non-Platinum Recruit Archetype Builds (all 9 animations + 6 physical 3D Hand Signals!)
    mpfb_base.build_hostess_variant(
        "Recruit_CuteMini.fbx",
        hair_style="bob", hair_col=(0.24, 0.14, 0.08),
        dress_col=(0.86, 0.44, 0.50), lip_col=(0.82, 0.34, 0.44),
        tiara=False, necklace=False
    )
    mpfb_base.build_hostess_variant(
        "Recruit_ClassicWrap.fbx",
        hair_style="waves", hair_col=(0.08, 0.05, 0.04),
        dress_col=(0.14, 0.46, 0.42), lip_col=(0.74, 0.22, 0.28),
        tiara=False, necklace=True
    )
    mpfb_base.build_hostess_variant(
        "Recruit_KimonoGown.fbx",
        hair_style="updo", hair_col=(0.04, 0.03, 0.04),
        dress_col=(0.46, 0.06, 0.16), lip_col=(0.78, 0.14, 0.20),
        tiara=False, necklace=False
    )
    mpfb_base.build_hostess_variant(
        "Recruit_LuxuryCouture.fbx",
        hair_style="waves", hair_col=(0.48, 0.32, 0.16),
        dress_col=(0.86, 0.68, 0.28), lip_col=(0.76, 0.18, 0.26),
        tiara=True, necklace=True
    )
    print("ALL 7 extra MPFB2 3D Cast builds (3 Customers + 4 Recruits) exported cleanly!")


if __name__ == "__main__":
    main()
