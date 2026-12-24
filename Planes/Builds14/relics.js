// Isolated SVG fragments for the discussion board. Every icon uses the same 100 × 100 viewBox.
const relics = {
  barrel: `
    <g stroke="#281820" stroke-linejoin="round" stroke-linecap="round" stroke-width="4">
      <path fill="#9d4120" d="M19 18Q5 52 19 83C28 97 72 97 81 83Q95 52 81 18Z"/>
      <path fill="#e87525" d="M21 21Q12 48 20 74Q42 86 65 76Q72 48 67 21Z" stroke="none"/>
      <path fill="#ffb138" d="M28 34Q22 57 29 74L39 76Q36 56 41 36Z" stroke="none"/>
      <path d="M30 27Q20 51 31 85M44 29L45 88M60 28Q65 55 59 87M73 27Q83 52 71 86" fill="none" stroke="#6b291c" stroke-width="3"/>
      <path d="M34 41L32 51M55 59L54 68M70 46L71 53" fill="none" stroke="#7f2c18" stroke-width="2"/>
      <path fill="#46617a" d="M14 25Q49 44 86 25L88 36Q53 55 12 36ZM12 63Q45 80 88 63L85 75Q51 93 15 75Z"/>
      <path fill="#99c5c6" d="M16 28Q50 45 84 28L85 31Q49 48 15 31ZM15 67Q48 81 85 67L84 70Q51 85 16 70Z" stroke="none"/>
      <ellipse cx="50" cy="19" rx="33" ry="13" fill="#ffba40"/>
      <ellipse cx="50" cy="19" rx="24" ry="7" fill="#b35121" stroke-width="3"/>
      <path d="M33 21L48 14M50 24L65 17" stroke="#61261f" stroke-width="2"/>
      <path d="M24 33L24 35M76 33L76 35M24 72L24 74M76 72L76 74" stroke="#ffd45b" stroke-width="5"/>
      <path d="M47 36L64 42L67 58L54 69L38 64L34 47Z" fill="#ffc140"/>
      <path d="M45 45L55 52L46 59" stroke="#71241c" stroke-width="5" fill="none"/>
    </g>`,
  horn: `
    <g stroke="#271822" stroke-linecap="round" stroke-linejoin="round" stroke-width="4">
      <path d="M11 70Q51 84 49 14L91 46Q64 102 9 81Z" fill="#bd6329"/>
      <path d="M14 72Q55 80 51 19L84 43Q60 89 14 77Z" fill="#ffd075" stroke="none"/>
      <path d="M30 72Q57 61 54 28L66 37Q64 62 30 72" fill="#fff5c3" stroke="none"/>
      <path d="M13 68L16 84L8 83L5 71Z" fill="#ffb62c"/>
      <path d="M26 69Q33 74 31 87L42 87Q42 73 35 65Z" fill="#f45320"/>
      <path d="M38 61Q48 64 54 84L66 78Q59 56 44 52Z" fill="#fdb12d"/>
      <path d="M44 59L50 62L50 57M54 68L60 71L55 75" stroke="#934020" fill="none" stroke-width="2"/>
      <path d="M44 43Q63 43 75 70L91 47L49 13Z" fill="#0c8b83"/>
      <path d="M48 32Q65 34 74 53L64 48L55 47Z" fill="#82e6b2" stroke="none"/>
      <path d="M46 39Q68 46 78 65" stroke="#ffc549" fill="none"/>
      <path fill="#ffb522" d="M49 10C63-1 102 33 93 50L87 58C70 66 40 28 44 18Z"/>
      <ellipse transform="rotate(42 71 30)" cx="71" cy="30" rx="27" ry="12" fill="#ffde6e" stroke-width="3"/>
      <ellipse transform="rotate(42 71 30)" cx="71" cy="30" rx="21" ry="8" fill="#281927" stroke="none"/>
      <path d="M61 18Q73 21 82 37Q71 24 61 23Z" stroke="none" fill="#ae4530"/>
      <path d="M34 15L37 24M20 31L31 34M21 48L30 44" stroke="#ffd94b" stroke-width="5"/>
    </g>`,
  ice: `
    <g stroke="#121d3c" stroke-width="4" stroke-linejoin="round">
      <path fill="#1452b4" d="M29 79L6 55L9 32L31 42L38 59L44 25L62 5L74 28L68 48L92 34L91 59L70 81L47 91Z"/>
      <path fill="#26baf8" d="M11 36L29 45L44 81L10 54ZM46 27L62 10L63 32L45 85L40 61ZM64 56L89 40L68 77L51 85Z" stroke="none"/>
      <path fill="#c6ffff" d="M10 36L25 48L33 69L11 53ZM46 27L62 10L56 30L41 58ZM56 72L66 54L89 40L68 62Z" stroke="none"/>
      <path fill="#3be5fe" d="M63 11L71 28L57 64L64 32Z" stroke="none"/>
      <path d="M33 53L46 85L64 52" stroke="#103b77" fill="none" stroke-width="3"/>
      <path d="M42 84L51 62L55 64L57 45M22 48L30 59M68 67L79 57" fill="none" stroke="#efffff" stroke-width="3"/>
      <path d="M9 77L24 72L32 85L14 86ZM71 87L80 73L94 78L88 89Z" fill="#5be8fc" stroke-width="3"/>
      <path fill="#fff" stroke="#126caa" stroke-width="2" d="M29 7L32 19L43 22L32 25L29 37L26 25L15 22L26 19ZM83 10L85 17L92 19L85 21L83 29L81 21L74 19L81 17Z"/>
    </g>`,
  crate: `
    <g stroke="#291822" stroke-width="4" stroke-linecap="round" stroke-linejoin="round">
      <path fill="#934421" d="M8 23L26 9L90 12L92 75L76 91L8 87Z"/>
      <path fill="#ffb33a" d="M8 23L26 9L90 12L76 26Z"/>
      <path fill="#db6823" d="M8 23L76 26L76 91L8 87Z"/>
      <path d="M25 25V87M43 26V89M59 27V89M33 13L46 22M84 23V74L78 80" fill="none" stroke="#722d1b" stroke-width="3"/>
      <path d="M31 38L31 53M51 62L51 80M19 53L19 67M64 39L64 46" fill="none" stroke="#ffab46" stroke-width="2"/>
      <path d="M10 77L65 26L76 36L21 88L8 86ZM8 35L18 24L76 78L76 90L64 90Z" fill="#f4a037" stroke-width="3"/>
      <path d="M13 33L18 29L69 77M18 77L32 64M51 47L65 33" fill="none" stroke="#ffe182" stroke-width="3"/>
      <path d="M8 23L23 24L20 37L8 39ZM62 25L76 26L76 41L64 38ZM8 72L21 74L23 88L8 87ZM62 90L64 77L76 75L76 91Z" fill="#48607a" stroke-width="3"/>
      <path d="M76 26L90 12L90 27L76 41ZM76 75L92 60L92 75L76 91Z" fill="#34425a" stroke-width="3"/>
      <path d="M15 30H16M69 32H70M15 80H16M69 83H70" stroke="#ffd450" stroke-width="5"/>
    </g>`,
  rock: `
    <g stroke="#1b1929" stroke-width="4" stroke-linejoin="round">
      <path fill="#3d435e" d="M8 65L21 32L42 14L66 17L83 36L92 69L80 83L39 90L11 80Z"/>
      <path fill="#687f94" d="M9 66L22 32L49 39L64 58L54 77L22 79ZM49 39L65 18L82 37L64 58Z" stroke-width="3"/>
      <path fill="#9aafb1" d="M21 32L42 14L66 17L49 39Z" stroke-width="3"/>
      <path d="M11 66L24 35L41 40L26 43ZM29 30L43 17L60 19L44 22ZM50 40L65 22L60 37L56 46Z" stroke="none" fill="#dbe2c9"/>
      <path fill="#444d68" stroke="none" d="M27 72L43 46L65 59L53 79L32 81ZM68 58L81 41L88 66L78 59Z"/>
      <path fill="#1b1929" stroke="none" d="M50 39L37 50L42 54L28 68L49 53L43 49L52 43ZM63 58L75 66L70 75L80 65Z"/>
      <path fill="#536676" d="M7 79L13 67L26 65L38 79L32 89L16 89ZM65 83L73 68L84 66L95 78L88 88L72 90Z" stroke-width="3"/>
      <path fill="#a5b4ac" d="M10 78L14 69L24 67L30 74L21 72ZM69 81L75 70L84 68L87 73L80 73Z" stroke="none"/>
    </g>`,
  chain: `
    <g stroke="#211925" stroke-width="4" stroke-linecap="round" stroke-linejoin="round">
      <g transform="rotate(34 50 50)">
        <path fill-rule="evenodd" fill="#798ca4" d="M33 13A17 17 0 0 1 67 13V31A17 17 0 0 1 33 31ZM44 13V31A6 6 0 0 0 56 31V13A6 6 0 0 0 44 13ZM33 69A17 17 0 0 1 67 69V87A17 17 0 0 1 33 87ZM44 69V87A6 6 0 0 0 56 87V69A6 6 0 0 0 44 69Z"/>
        <path d="M39 21V13Q39 2 50 2M39 83V69Q39 58 50 58" stroke="#e1f4ef" fill="none" stroke-width="3"/>
        <rect x="43" y="23" width="14" height="54" rx="7" fill="#db652a"/>
        <path d="M48 31V68" stroke="#ffdb6c" stroke-width="3"/>
        <path d="M39 50L50 37L61 50L50 63Z" fill="#ffae24"/>
        <path d="M46 50L50 44L54 50L50 56Z" stroke="none" fill="#c42f1c"/>
      </g>
      <path d="M15 29L27 36M14 47L25 46M75 54L86 52M73 64L84 70" stroke="#ffbd36" stroke-width="5"/>
    </g>`,
  chandelier: `
    <g stroke="#221827" stroke-linecap="round" stroke-linejoin="round" stroke-width="4">
      <path d="M50 6V16L15 66M50 16L85 66M50 14V82" stroke-width="8" fill="none"/>
      <path d="M50 12L15 66M50 12L85 66" stroke="#8c9aaa" stroke-dasharray="4 5" stroke-width="3" fill="none"/>
      <circle cx="50" cy="12" r="8" fill="#ffbe30"/>
      <path d="M10 58Q50 45 90 58V70Q52 94 10 70Z" fill="#49546a"/>
      <path d="M8 61V45Q15 41 22 45V66ZM78 66V45Q85 41 92 45V61ZM42 72V53Q50 48 58 53V72Z" fill="#fff2b0" stroke-width="3"/>
      <path d="M13 46C-2 38 16 23 14 16C24 28 31 40 13 46ZM87 46C68 41 82 28 84 16C93 28 103 38 87 46ZM50 54C30 46 50 32 49 23C62 38 64 48 50 54Z" fill="#ff6016" stroke-width="3"/>
      <path d="M15 43Q10 40 16 31Q23 40 15 43ZM85 43Q79 39 85 31Q92 39 85 43ZM50 51Q44 48 51 39Q58 47 50 51Z" fill="#ffe952" stroke="none"/>
      <path d="M5 58Q50 78 95 58L91 73Q50 95 9 73Z" fill="#3e4c62"/>
      <path d="M10 63Q50 81 90 63" fill="none" stroke="#ffc138"/>
      <path d="M16 72L22 87L28 77ZM72 77L78 87L84 72ZM39 78L50 66L61 78L50 95Z" fill="#ffae26" stroke-width="3"/>
      <path d="M45 78L50 72L55 78L50 86Z" fill="#c74421" stroke="none"/>
    </g>`,
  arrow: `
    <g stroke="#271827" stroke-width="4" stroke-linejoin="round" stroke-linecap="round">
      <path d="M6 48L15 33L37 37L29 49L37 63L15 67L6 52Z" fill="#d73d21"/>
      <path d="M16 45L22 39M26 45L30 41M16 55L22 61M26 55L30 59" stroke="#ffae35" stroke-width="3"/>
      <path d="M5 46H74V54H5Z" fill="#ea8320"/>
      <path d="M8 48H70" stroke="#ffd676" stroke-width="2"/>
      <path d="M63 30L96 50L63 70L69 54H60V46H69Z" fill="#7595ae"/>
      <path d="M67 35L91 50H70L73 45Z" fill="#efffe9" stroke="none"/>
      <path d="M69 50H88" stroke-width="2"/>
      <path d="M57 44H64V56H57Z" fill="#ffb929" stroke-width="3"/>
    </g>`
};
