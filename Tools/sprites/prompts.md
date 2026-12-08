# Промпты кадров спрайтов зверя

Кадры для `build-set.mjs` рисуют генераторы изображений по тексту, без референсов: размер 1024×1024, фон — плоский
пурпур, его вырезает `prepare-sprite.mjs`. Промпты — исходник рисунков: новый кадр того же ракурса генерируйте тем же
текстом. Модель — GPT Image 2.6 (`openai/gpt-image-2.6-flare`), с качеством `auto` кадр стоит 6–10 ₽. Seedream и
Nano Banana на тех же промптах давали наклонный корпус и шумный фон.

Во всех промптах стиль задают первые слова («2D game sprite … flat cartoon style of RimWorld animal sprites: simple
shapes, thick dark outline, soft airbrushed shading»), а ровный ключевой фон — последняя фраза. Пропорции заданы
числом («about a third of its total length», сбоку — отношением 3:1): без этого зверь получается тонким, как змея.

## north.png — зверь сверху, головой вверх

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: a plump, thick-bodied legless lizard seen from directly above, lying on the ground: its head at the top of the picture, its tail toward the bottom. Its trunk is wide, about a third of its total length, with a small rounded head, a blunt snout and two small dark eyes on the sides, and a pointed tail that makes up the lower third. Muted olive-green body, one thin bright turquoise glowing line running along the center of the back from the head to the tail tip. No legs visible. Composition: one creature, centered, vertical, whole body visible with margins, straight, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

## south.png — зверь сверху, головой вниз

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: a plump, thick-bodied legless lizard seen from directly above, lying on the ground: its head at the bottom of the picture with the top of the head and two small dark eyes visible, its tail toward the top. Its trunk is wide, about a third of its total length, with a small rounded head and a blunt snout, and a pointed tail that makes up the upper third. Muted olive-green body, one thin bright turquoise glowing line running along the center of the back from the head to the tail tip. No legs visible. Composition: one creature, centered, vertical, whole body visible with margins, straight, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

## skeleton_east.png — скелет сбоку

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: the skeleton of a small legless lizard (like a slow worm), seen strictly from the side in profile, facing right, lying horizontally. White bones: a smooth rounded skull with one dark eye socket and a short blunt snout, a short backbone with five or six thin ribs curving down from it, and a very long tail made of a single tapering chain of small vertebrae ending in a point. No legs, no flesh. Composition: one creature, centered, whole body visible with margins, body level, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

## skeleton_north.png — скелет сверху, черепом вверх

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: the skeleton of a small legless lizard (like a slow worm) seen from directly above, lying on the ground: skull at the top of the picture, long tail toward the bottom. White bones: a rounded skull with two dark eye sockets, a short backbone with five or six pairs of thin ribs sticking out sideways, and a very long tail made of a single tapering chain of small vertebrae ending in a point. No legs, no flesh. Composition: one skeleton, centered, vertical, whole body visible with margins, straight, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

## skeleton_south.png — скелет сверху, черепом вниз

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: the skeleton of a small legless lizard (like a slow worm) seen from directly above, lying on the ground: skull at the bottom of the picture with two dark eye sockets, long tail toward the top. White bones: a rounded skull, a short backbone with five or six pairs of thin ribs sticking out sideways, and a very long tail made of a single tapering chain of small vertebrae ending in a point. No legs, no flesh. Composition: one skeleton, centered, vertical, whole body visible with margins, straight, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

## east.png — зверь сбоку

```text
2D game sprite for a top-down colony simulator, in the flat cartoon style of RimWorld animal sprites: simple shapes, thick dark outline, soft airbrushed shading, no realistic detail. Subject: a plump, stout, legless lizard seen strictly from the side in profile, facing right, lying horizontally. It is short and chunky for its length: from snout to tail tip it is only about three times as long as it is tall (length-to-height ratio about 3:1). The trunk is a thick rounded tube of nearly constant depth from the neck to the hips, with a gently curved back and belly, and it tapers into a pointed tail that makes up the last third of its length; a small broad head with a blunt snout, a slight brow ridge and one small dark eye. Muted olive-green body, slightly darker on the belly, one thin bright turquoise glowing line running along the top of the back from the head to the tail tip. Legs hidden under the body, no legs visible. Composition: one creature, centered, whole body visible with margins, body level, not tilted. Background: perfectly flat solid magenta (#FF00FF), no gradient, no ground shadow, no texture. No text, no watermark, no other objects.
```

Сбоку генератор уводит зверя в тонкую змею сильнее, чем сверху: «about a quarter as tall as the whole body is long»
дала корпус в 0,18 длины, «about a third as tall» — в 0,17. Сработало отношение длины к высоте целыми числами — «only
about three times as long as it is tall (length-to-height ratio about 3:1)»: корпус получился 0,26 длины — между
прежними попытками и видами сверху (ширина 0,32–0,38).
