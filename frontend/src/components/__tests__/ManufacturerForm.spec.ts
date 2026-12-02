import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import ManufacturerForm from '../ManufacturerForm.vue'
import type { ManufacturerRequest } from '@/types/api'

const emptyValues: ManufacturerRequest = {
  name: '',
  country: '',
  headquartersCity: '',
  foundedYear: null,
  latitude: null,
  longitude: null,
}

function mountForm(props: Partial<InstanceType<typeof ManufacturerForm>['$props']> = {}) {
  return mount(ManufacturerForm, {
    props: {
      initialValues: emptyValues,
      fieldErrors: {},
      submitting: false,
      submitLabel: 'Create',
      ...props,
    },
    global: { stubs: { RouterLink: true } },
  })
}

describe('ManufacturerForm', () => {
  it('emits the entered values with numbers parsed', async () => {
    const wrapper = mountForm()

    await wrapper.find('#name').setValue('Nintendo')
    await wrapper.find('#country').setValue('Japan')
    await wrapper.find('#headquartersCity').setValue('Kyoto')
    await wrapper.find('#foundedYear').setValue('1889')
    await wrapper.find('#latitude').setValue('34.9697')
    await wrapper.find('#longitude').setValue('135.7556')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toEqual([
      [
        {
          name: 'Nintendo',
          country: 'Japan',
          headquartersCity: 'Kyoto',
          foundedYear: 1889,
          latitude: 34.9697,
          longitude: 135.7556,
        },
      ],
    ])
  })

  it('sends null for a cleared number field so the API reports it as required', async () => {
    const wrapper = mountForm({ initialValues: { ...emptyValues, foundedYear: 1990 } })

    await wrapper.find('#foundedYear').setValue('')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toMatchObject({ foundedYear: null })
  })

  it('shows server field errors next to the matching input', () => {
    const wrapper = mountForm({
      fieldErrors: { foundedYear: ['Founded year cannot be in the future.'] },
    })

    const input = wrapper.find('#foundedYear')
    expect(input.attributes('aria-invalid')).toBe('true')
    expect(input.attributes('aria-describedby')).toBe('foundedYear-error')
    expect(wrapper.find('#foundedYear-error').text()).toBe('Founded year cannot be in the future.')
    expect(wrapper.find('#name').attributes('aria-invalid')).toBe('false')
  })

  it('disables the submit button while saving', () => {
    const wrapper = mountForm({ submitting: true })

    const button = wrapper.find('button[type="submit"]')
    expect(button.attributes('disabled')).toBeDefined()
    expect(button.text()).toBe('Saving…')
  })
})
