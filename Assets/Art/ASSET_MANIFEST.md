# Кандидаты бесплатных GLB для MVP

ВАЖНО: это предварительный список кандидатов, а не подтверждение того, что файлы скачаны, импортированы или проверены в Unity. Сведения о CC0 и размерах приведены по исходным каталогам и требуют повторной проверки на страницах каждой модели перед использованием. Не считать модель частью проекта, пока её файл, формат, размер, материалы и лицензия не проверены и не зафиксированы вместе с ассетом.

| Модель | Прямая ссылка на GLB | Лицензия | Размер / особенности |
|---|---|---|---|
| Mini Character (Female A), Kenney | https://cdn.vibegamer.io/assets/mini-characters-female-a-kenney/406a635e92/mini-characters-female-a-kenney.glb | CC0 1.0 | 73 KB; 32 анимации, включая idle/walk/sprint |
| Mini Character (Male C), Kenney | https://cdn.vibegamer.io/assets/mini-characters-male-c-kenney/0af0a94322/mini-characters-male-c-kenney.glb | CC0 1.0 | 72 KB; 32 анимации |
| Realistic Human, Mint | https://mint.gg/free-3d-models/download/realistic-human.glb | CC0 1.0 | 1.3 MB; статичная модель, 19,602 треугольника |
| Hospital Building, Mint | https://mint.gg/free-3d-models/download/hospital-building.glb | CC0 1.0 | 2.3 MB; 19,690 треугольников, 3 текстуры |
| Hospital Ward, Grab3D | https://grab3d.com/dl/hospital-ward/hospital-ward.glb | CC0 1.0 | 3.0 MB (полная) / 1.6 MB (Light); PBR Base Color, Roughness, Metallic, Normal |
| Adjustable Hospital Bed, Mint | https://mint.gg/free-3d-models/download/adjustable-hospital-bed.glb | CC0 1.0 | 1.8 MB; 3 встроенные текстуры |
| Blood Pressure Monitor, Mint | https://mint.gg/free-3d-models/download/blood-pressure-monitor.glb | CC0 1.0 | 1.2 MB |
| Antique Brass Microscope, Mint | https://mint.gg/free-3d-models/download/antique-brass-microscope.glb | CC0 1.0 | 1.8 MB |
| Benchtop Lab Centrifuge, Mint | https://mint.gg/free-3d-models/download/benchtop-lab-centrifuge.glb | CC0 1.0 | 1.4 MB |
| Coffee Shop Interior, Mint | https://mint.gg/free-3d-models/download/coffee-shop-interior.glb | CC0 1.0 | 1.4 MB; стойка и кофемашина в одном объекте |
| Warehouse, Grab3D | https://grab3d.com/dl/warehouse/warehouse.glb | CC0 1.0 | 2.6 MB (полная) / 1.3 MB (Light); PBR карты |
| Workbench, Grab3D | https://grab3d.com/dl/workbench/workbench.glb | CC0 1.0 | 1.0 MB; 8,902 треугольника, подвижный ящик |
| Office Desk, Grab3D | https://grab3d.com/dl/office-desk/office-desk.glb | CC0 1.0 | 945 KB; 10,000 треугольников, подвижный ящик |
| Low Poly Laptop, Mint | https://mint.gg/free-3d-models/download/low-poly-laptop.glb | CC0 1.0 | 1.6 MB; 19,554 треугольника |

## Источники и подтверждение лицензий
- Kenney Mini Characters: https://kenney.nl/assets/mini-characters — CC0 1.0.
- VibeGamer GLB-каталог с точными размерами, анимациями и исходной атрибуцией: https://vibegamer.io/assets/free-glb-models
- Mint: https://mint.gg — на страницах отдельных моделей указан CC0 1.0 и размер GLB.
- Grab3D: https://grab3d.com — на карточках моделей указаны CC0 1.0, размеры и PBR-каналы.

## Важные замечания по Unity
- GLB не является нативным форматом Unity. Использовать glTFast, зафиксировав версию пакета в проекте.
- У Kenney Mini Characters есть встроенные клипы; проверить Avatar/rig и названия клипов при импорте.
- Realistic Human от Mint — статичный меш; для анимации нужен отдельный совместимый humanoid rig/набор движений.
- Для мобильной игры не загружать все ассеты в одну сцену. Подгружать окружение выбранной смены отдельно.
- «Размер меньше 10 МБ» не означает, что модель уже оптимальна: проверять количество материалов, draw calls, текстуры и overdraw.
