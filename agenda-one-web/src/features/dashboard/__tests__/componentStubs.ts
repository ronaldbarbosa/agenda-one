import { defineComponent, h } from 'vue'

function modelStub(name: string, inputType = 'text') {
  return defineComponent({
    name,
    inheritAttrs: false,
    props: {
      modelValue: { type: [String, Number, Boolean, Date, null], default: null },
      inputId: { type: String, default: undefined },
      id: { type: String, default: undefined },
      disabled: { type: Boolean, default: false },
      label: { type: String, default: undefined },
    },
    emits: ['update:modelValue'],
    setup(props, { attrs, emit, slots }) {
      return () =>
        h(
          'input',
          {
            ...attrs,
            id: props.inputId ?? props.id,
            type: inputType,
            disabled: props.disabled,
            checked: inputType === 'checkbox' ? Boolean(props.modelValue) : undefined,
            value:
              props.modelValue instanceof Date
                ? props.modelValue.toISOString()
                : props.modelValue == null
                  ? ''
                  : String(props.modelValue),
            onInput: (event: Event) => {
              const target = event.target as HTMLInputElement
              if (inputType === 'checkbox') {
                emit('update:modelValue', target.checked)
              } else if (inputType === 'number') {
                emit('update:modelValue', target.value === '' ? null : Number(target.value))
              } else if (inputType === 'date' || name === 'DatePicker') {
                emit('update:modelValue', target.value ? new Date(target.value) : null)
              } else {
                emit('update:modelValue', target.value)
              }
            },
            onChange: (event: Event) => {
              if (inputType === 'checkbox') {
                emit('update:modelValue', (event.target as HTMLInputElement).checked)
              }
            },
            'aria-label': props.label,
          },
          slots.default?.(),
        )
    },
  })
}

export const InputTextStub = modelStub('InputText')
export const TextareaStub = modelStub('Textarea')
export const InputNumberStub = modelStub('InputNumber', 'number')
export const CheckboxStub = modelStub('Checkbox', 'checkbox')
export const DatePickerStub = modelStub('DatePicker')
export const PasswordStub = modelStub('PasswordStub', 'password')

export const SelectStub = defineComponent({
  name: 'SelectStub',
  inheritAttrs: false,
  props: {
    modelValue: { type: [String, Number], default: undefined },
    options: { type: Array, default: () => [] },
    id: { type: String, default: undefined },
    optionLabel: { type: String, default: undefined },
    optionValue: { type: String, default: undefined },
  },
  emits: ['update:modelValue'],
  setup(props, { attrs, emit, slots }) {
    const valorDaOpcao = (option: unknown) => {
      if (props.optionValue) return (option as Record<string, unknown>)[props.optionValue]
      if (option !== null && typeof option === 'object') return (option as { value?: unknown }).value
      return option
    }
    const rotuloDaOpcao = (option: unknown) => {
      if (props.optionLabel) return String((option as Record<string, unknown>)[props.optionLabel])
      if (option !== null && typeof option === 'object') {
        return String((option as { label?: unknown }).label ?? valorDaOpcao(option))
      }
      return String(option)
    }
    return () =>
      h(
        'select',
        {
          ...attrs,
          id: props.id,
          value: props.modelValue,
          onChange: (event: Event) => {
            const selecionado = (event.target as HTMLSelectElement).selectedIndex
            emit('update:modelValue', valorDaOpcao(props.options[selecionado]))
          },
        },
        (props.options as unknown[]).map((option, indice) =>
          h(
            'option',
            { value: String(valorDaOpcao(option) ?? '') },
            slots.option
              ? slots.option({ option, index: indice })
              : rotuloDaOpcao(option),
          ),
        ),
      )
  },
})

export const ButtonStub = defineComponent({
  name: 'ButtonStub',
  inheritAttrs: false,
  props: {
    type: { type: String, default: 'button' },
    label: { type: String, default: '' },
    disabled: { type: Boolean, default: false },
    loading: { type: Boolean, default: false },
  },
  setup(props, { attrs, slots }) {
    return () =>
      h(
        'button',
        { ...attrs, type: props.type, disabled: props.disabled },
        slots.default ? slots.default() : props.label,
      )
  },
})

export const DialogStub = defineComponent({
  name: 'DialogStub',
  setup(_, { slots }) {
    return () => h('div', { class: 'dialog-stub' }, slots.default?.())
  },
})

export const TagStub = defineComponent({
  name: 'TagStub',
  props: {
    value: { type: String, default: '' },
    severity: { type: String, default: undefined },
    rounded: { type: Boolean, default: false },
  },
  setup(props) {
    return () => h('span', { class: 'tag-stub' }, props.value)
  },
})

export const MessageStub = defineComponent({
  name: 'MessageStub',
  setup(_, { slots }) {
    return () => h('div', slots.default?.())
  },
})

export const stubs = {
  Button: ButtonStub,
  Checkbox: CheckboxStub,
  DatePicker: DatePickerStub,
  Dialog: DialogStub,
  InputNumber: InputNumberStub,
  InputText: InputTextStub,
  Message: MessageStub,
  Password: PasswordStub,
  Select: SelectStub,
  Tag: TagStub,
  Textarea: TextareaStub,
}
