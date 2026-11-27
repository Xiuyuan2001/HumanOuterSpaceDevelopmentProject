#!/usr/bin/env python3
import json
import re

PATH = "Assets/Scripts/Data/AlchemyDemoConfig.asset"
text = open(PATH, encoding="utf-8").read()

TAGS = {
    "equipment": """    tags:
    - id: equipment
      label: 
      value: 
      showInCard: 0
""",
    "prop": """    tags:
    - id: prop
      label: 
      value: 
      showInCard: 0
""",
}

NEW_ITEMS = {
    "waterpool": dict(
        kind=1,
        name="水池",
        icon="{fileID: 21300000, guid: 2e2e363476080d6dcee2506c516c687a, type: 3}",
        description="盛水的实验容器，放入水槽中央框位后开始观察浮沉。",
        weight="0",
        unlimited="0",
    ),
    "metal_ball": dict(
        kind=1,
        name="金属球",
        icon="{fileID: 21300000, guid: cc7f02cdf03abf418bdb23420d447053, type: 3}",
        description="实心金属球，可以放在天平上称重或放入水池观察浮沉。",
        weight="5",
        unlimited="1",
    ),
    "poise_weight": dict(
        kind=1,
        name="砝码",
        icon="{fileID: 21300000, guid: 123d22bc58c3c088c8c3beec3278ff37, type: 3}",
        description="标准校准砝码，用于天平配重。",
        weight="2",
        unlimited="1",
    ),
}


def q(value):
    return json.dumps(value, ensure_ascii=True)


def item_block(item_id, spec, tag):
    return f"""  - id: {item_id}
    kind: {spec['kind']}
    name: {q(spec['name'])}
    icon: {spec['icon']}
    description: {q(spec['description'])}
    fieldLabel: {q('未知字段')}
    fieldText: 
    weight: {spec['weight']}
{TAGS[tag]}    unlimited: {spec['unlimited']}
"""


# split item entries
start = text.index("  items:\n") + len("  items:\n")
end = text.index("  bags:\n")
items_text = text[start:end]
raw_blocks = re.split(r"(?=^  - id: )", items_text, flags=re.M)
blocks = [b for b in raw_blocks if b.strip()]

new_blocks = []
existing = {}
for block in blocks:
    item_id = re.match(r"  - id: (\S+)", block).group(1)
    existing[item_id] = block

# patch existing facility items
for item_id, tag in (("labScale", "equipment"), ("test_box", "prop")):
    block = existing[item_id]
    block = re.sub(r"^    hostFacilityId: .*\n", "", block, flags=re.M)
    if TAGS[tag] not in block:
        # also drop legacy lines if any
        block = re.sub(r"^    tags:.*(?:\n      .*)*\n", "", block, flags=re.M)
        block = re.sub(r"(^    weight: .*\n)", r"\1" + TAGS[tag], block, flags=re.M)
    existing[item_id] = block

# insert new items after test_box (before test_spell)
for item_id in ("waterpool", "metal_ball", "poise_weight"):
    existing[item_id] = item_block(item_id, NEW_ITEMS[item_id], "prop" if item_id != "waterpool" else "equipment")

order = []
for block in blocks:
    item_id = re.match(r"  - id: (\S+)", block).group(1)
    order.append(item_id)
    if item_id == "test_box":
        order.extend(["waterpool", "metal_ball", "poise_weight"])

items_out = "".join(existing[i] for i in order)
text = text[:start] + items_out + text[end:]

# facility bag starting items
bag_start = text.index("  - kind: 1\n    label:")
bag_items_start = text.index("    startingItems:\n", bag_start) + len("    startingItems:\n")
bag_items_end = text.index("    itemDisplay:", bag_items_start)
bag_item_template = """    - itemId: {item_id}
      quantity: {quantity}
      name: 
      fieldLabel: "\u672A\u77E5\u5B57\u6BB5"
      fieldText: 
"""
new_bag_items = "".join(
    bag_item_template.format(item_id=i, quantity=qty)
    for i, qty in (
        ("labScale", 1),
        ("waterpool", 1),
        ("test_box", 1),
        ("metal_ball", 1),
        ("poise_weight", 1),
    )
)
text = text[:bag_items_start] + new_bag_items + text[bag_items_end:]

open(PATH, "w", encoding="utf-8").write(text)
print("patched", PATH)
