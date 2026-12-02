import type { ManufacturerDto, ManufacturerRequest } from '@/types/api'
import { request } from './http'

// Request fields the form renders; used to place API validation errors next to inputs.
export const manufacturerFields = [
  'name',
  'country',
  'headquartersCity',
  'foundedYear',
  'latitude',
  'longitude',
] as const satisfies readonly (keyof ManufacturerRequest)[]

export function getManufacturers(): Promise<ManufacturerDto[]> {
  return request<ManufacturerDto[]>('/manufacturers')
}

export function getManufacturer(id: number): Promise<ManufacturerDto> {
  return request<ManufacturerDto>(`/manufacturers/${id}`)
}

export function createManufacturer(body: ManufacturerRequest): Promise<ManufacturerDto> {
  return request<ManufacturerDto>('/manufacturers', { method: 'POST', body })
}

export function updateManufacturer(id: number, body: ManufacturerRequest): Promise<void> {
  return request<void>(`/manufacturers/${id}`, { method: 'PUT', body })
}

export function deleteManufacturer(id: number): Promise<void> {
  return request<void>(`/manufacturers/${id}`, { method: 'DELETE' })
}
