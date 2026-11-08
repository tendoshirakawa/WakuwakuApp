// Words for excitement, joy and looking forward to something, in many languages.
// Many of them are spoken in countries that took part in Expo 2025.
// app.js shows one of them after each saved click, and some of them fly out when the balloon pops.
// 学習メモ: 言葉の一覧は app.js から分けた。数が多く、画面の動きとは関係なく増やしたり直したりできるようにするため。
// index.html で app.js より先に読み込むので、app.js から WAKUWAKU_WORDS として使える。

const WAKUWAKU_WORDS = [
  // Japanese
  "わくわく",
  "ワクワク",
  "ドキドキ",
  "うきうき",
  "ウキウキ",
  "ときめき",
  "たのしみ!",
  // English
  "excitement",
  "thrilled!",
  "can't wait!",
  "Yay!",
  "Woohoo!",
  "So exciting!",
  // Korean
  "설렘",
  "두근두근",
  "신나요",
  "기대돼요",
  // Chinese
  "期待",
  "兴奋",
  "激动",
  "好期待",
  "心动",
  // Chinese (Traditional) and Cantonese
  "興奮",
  "好興奮",
  // Thai
  "ตื่นเต้น",
  "สนุก",
  // Vietnamese
  "háo hức",
  "phấn khích",
  // Lao
  "ຕື່ນເຕັ້ນ",
  // Khmer
  "រំភើប",
  // Burmese
  "စိတ်လှုပ်ရှားမှု",
  // Indonesian
  "semangat",
  "antusias",
  "seru!",
  // Malay
  "teruja",
  // Filipino
  "kasabikan",
  "masaya",
  // Mongolian
  "догдлол",
  // Hindi
  "उत्साह",
  "रोमांच",
  "जोश",
  // Marathi
  "उत्सुकता",
  // Nepali
  "रोमाञ्च",
  // Bengali
  "উত্তেজনা",
  "উৎসাহ",
  // Tamil
  "உற்சாகம்",
  // Telugu
  "ఉత్సాహం",
  // Kannada
  "ಉತ್ಸಾಹ",
  // Malayalam
  "ആവേശം",
  // Gujarati
  "ઉત્સાહ",
  // Punjabi
  "ਉਤਸ਼ਾਹ",
  // Sinhala
  "උද්‍යෝගය",
  // Urdu
  "جوش",
  "ولولہ",
  // Persian
  "هیجان",
  "شوق",
  // Arabic
  "حماسة",
  "فرحة",
  // Hebrew
  "התרגשות",
  "שמחה",
  // Turkish
  "heyecan",
  "coşku",
  // Azerbaijani
  "həyəcan",
  // Uzbek
  "hayajon",
  // Kazakh
  "қуаныш",
  // Kyrgyz
  "толкундануу",
  // Tajik
  "ҳаяҷон",
  // Georgian
  "აღფრთოვანება",
  // Armenian
  "ոգևորություն",
  // Russian
  "восторг",
  "волнение",
  "предвкушение",
  // Ukrainian
  "захоплення",
  "хвилювання",
  // Belarusian
  "захапленне",
  // Bulgarian
  "вълнение",
  // Serbian
  "узбуђење",
  // Macedonian
  "воодушевување",
  // Croatian
  "uzbuđenje",
  // Bosnian
  "oduševljenje",
  // Slovenian
  "navdušenje",
  // Czech
  "nadšení",
  // Slovak
  "nadšenie",
  // Polish
  "ekscytacja",
  "podekscytowanie",
  // Hungarian
  "izgalom",
  "lelkesedés",
  // Romanian
  "entuziasm",
  "emoție",
  // Greek
  "ενθουσιασμός",
  "ανυπομονησία",
  // Albanian
  "entuziazëm",
  // German
  "Vorfreude",
  "Begeisterung",
  "Juhu!",
  // Luxembourgish
  "Virfreed",
  // Dutch
  "vreugde",
  "Zin in!",
  // French
  "enthousiasme",
  "frisson",
  "J'ai hâte !",
  // Italian
  "emozione",
  "che emozione!",
  // Spanish
  "ilusión",
  "emoción",
  "¡qué emoción!",
  "alegría",
  // Catalan
  "il·lusió",
  // Basque
  "ilusioa",
  // Portuguese
  "empolgação",
  "animação",
  "alegria",
  // Maltese
  "eċitament",
  // Irish
  "sceitimíní",
  // Welsh
  "cyffro",
  // Swedish
  "förväntan",
  "spänning",
  // Norwegian
  "forventning",
  "spenning",
  // Danish
  "begejstring",
  "spænding",
  // Icelandic
  "tilhlökkun",
  // Finnish
  "innostus",
  "jännitys",
  // Estonian
  "elevus",
  "põnevus",
  // Latvian
  "sajūsma",
  // Lithuanian
  "jaudulys",
  // Swahili
  "shauku",
  "msisimko",
  // Amharic
  "ደስታ",
  // Somali
  "farxad",
  // Hausa
  "farin ciki",
  // Yoruba
  "ìtara",
  "ayọ̀",
  // Igbo
  "obi ụtọ",
  // Zulu
  "injabulo",
  // Xhosa
  "uvuyo",
  // Afrikaans
  "opgewondenheid",
  // Kinyarwanda
  "ibyishimo",
  // Malagasy
  "fientanam-po",
  // Haitian Creole
  "kè kontan",
  // Quechua
  "kusikuy",
  // Guarani
  "vy'a",
  // Māori
  "harikoa",
  // Hawaiian
  "hauʻoli",
  // Samoan
  "fiafia",
  // Tongan
  "fiefia",
  // Fijian
  "marau",
  // Tok Pisin
  "amamas"
];
