// Sanity Studio schema for the scenario content. Drop these types into any Studio's schemaTypes
// (for example the studio of a project that already exists) and an author can add places, write
// scenarios and press Publish without touching the game. The field names match the GROQ query in
// Assets/Scripts/ContentLoader.cs.
export const choice = {
  name: 'choice', title: 'Choice', type: 'object',
  fields: [
    { name: 'label', type: 'string', validation: (r) => r.required() },
    { name: 'xp', type: 'number', initialValue: 0, validation: (r) => r.required().min(0) },
    { name: 'next', title: 'Next node id', type: 'string', validation: (r) => r.required() },
    { name: 'feedback', type: 'text', rows: 2 },
  ],
}

export const storyNode = {
  name: 'storyNode', title: 'Story node', type: 'object',
  fields: [
    { name: 'id', type: 'string', validation: (r) => r.required() },
    { name: 'text', type: 'text', rows: 4, validation: (r) => r.required() },
    { name: 'ending', type: 'boolean', initialValue: false },
    { name: 'outcome', type: 'string', hidden: ({ parent }) => !parent?.ending },
    { name: 'choices', type: 'array', of: [{ type: 'choice' }], hidden: ({ parent }) => parent?.ending },
  ],
  preview: { select: { title: 'id', subtitle: 'text' } },
}

export const scenario = {
  name: 'scenario', title: 'Scenario', type: 'document',
  fields: [
    { name: 'title', type: 'string', validation: (r) => r.required() },
    { name: 'intro', type: 'text', rows: 2 },
    { name: 'start', title: 'Start node id', type: 'string', validation: (r) => r.required() },
    { name: 'nodes', type: 'array', of: [{ type: 'storyNode' }] },
  ],
}

export const place = {
  name: 'place', title: 'Place on the map', type: 'document',
  fields: [
    { name: 'name', type: 'string', validation: (r) => r.required() },
    { name: 'blurb', type: 'text', rows: 2 },
    { name: 'x', title: 'Map x (percent)', type: 'number', validation: (r) => r.required().min(0).max(100) },
    { name: 'y', title: 'Map y (percent)', type: 'number', validation: (r) => r.required().min(0).max(100) },
    { name: 'color', title: 'Building colour (hex)', type: 'string', initialValue: '#4f8fd8' },
    { name: 'order', type: 'number' },
    { name: 'scenario', type: 'reference', to: [{ type: 'scenario' }] },
  ],
}

export const schemaTypes = [choice, storyNode, scenario, place]
