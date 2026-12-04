import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import ConsoleForm from '../ConsoleForm.vue'
import type { ConsoleRequest, ManufacturerDto } from '@/types/api'

const emptyValues: ConsoleRequest = {
  name: '',
  manufacturerId: null,
  releaseYear: null,
  unitsSold: null,
}

const manufacturers: ManufacturerDto[] = [
  {
    id: 1,
    name: 'Nintendo',
    country: 'Japan',
    headquartersCity: 'Kyoto',
    foundedYear: 1889,
    latitude: 34.9697,
    longitude: 135.7556,
  },
  {
    id: 2,
    name: 'Sega',
    country: 'Japan',
    headquartersCity: 'Tokyo',
    foundedYear: 1960,
    latitude: 35.6528,
    longitude: 139.7406,
  },
]

function mountForm(props: Partial<InstanceType<typeof ConsoleForm>['$props']> = {}) {
  return mount(ConsoleForm, {
    props: {
      initialValues: emptyValues,
      manufacturers,
      fieldErrors: {},
      submitting: false,
      submitLabel: 'Create',
      ...props,
    },
    global: { stubs: { RouterLink: true } },
  })
}

describe('ConsoleForm', () => {
  it('lists manufacturers with their founded year after an empty placeholder', () => {
    const options = mountForm().findAll('#manufacturerId option')

    expect(options.map((o) => o.text())).toEqual([
      'Select a manufacturer',
      'Nintendo (founded 1889)',
      'Sega (founded 1960)',
    ])
    expect(options[0]?.attributes('value')).toBe('')
  })

  it('blocks submitting without a manufacturer through native validation', () => {
    const select = mountForm().get<HTMLSelectElement>('#manufacturerId').element

    expect(select.value).toBe('')
    expect(select.validity.valueMissing).toBe(true)
  })

  it('echoes units sold with separators so large numbers are easy to check', async () => {
    const wrapper = mountForm()
    expect(wrapper.find('#unitsSold-hint').exists()).toBe(false)

    await wrapper.find('#unitsSold').setValue('30750000')

    expect(wrapper.get('#unitsSold-hint').text()).toBe('30,750,000')
    expect(wrapper.get('#unitsSold').attributes('aria-describedby')).toBe('unitsSold-hint')
  })

  it('emits the entered values with numbers parsed', async () => {
    const wrapper = mountForm()

    await wrapper.find('#name').setValue('Mega Drive')
    await wrapper.find('#manufacturerId').setValue(2)
    await wrapper.find('#releaseYear').setValue('1988')
    await wrapper.find('#unitsSold').setValue('30750000')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toEqual([
      [{ name: 'Mega Drive', manufacturerId: 2, releaseYear: 1988, unitsSold: 30750000 }],
    ])
  })

  it('preselects the current manufacturer when editing', () => {
    const wrapper = mountForm({
      initialValues: { name: 'NES', manufacturerId: 1, releaseYear: 1983, unitsSold: 61910000 },
    })

    expect(wrapper.get<HTMLSelectElement>('#manufacturerId').element.selectedIndex).toBe(1)
  })

  it('sends null for cleared number fields so the API reports them as required', async () => {
    const wrapper = mountForm({
      initialValues: { name: 'NES', manufacturerId: 1, releaseYear: 1983, unitsSold: 1 },
    })

    await wrapper.find('#unitsSold').setValue('')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toMatchObject({ unitsSold: null })
  })

  it('shows server field errors next to the matching input', () => {
    const wrapper = mountForm({
      fieldErrors: { releaseYear: ['Release year cannot be before the manufacturer was founded.'] },
    })

    const input = wrapper.find('#releaseYear')
    expect(input.attributes('aria-invalid')).toBe('true')
    expect(input.attributes('aria-describedby')).toBe('releaseYear-error')
    expect(wrapper.find('#releaseYear-error').text()).toBe(
      'Release year cannot be before the manufacturer was founded.',
    )
    expect(wrapper.find('#manufacturerId').attributes('aria-invalid')).toBe('false')
  })
})
