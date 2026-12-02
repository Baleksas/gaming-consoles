import type { ConsoleDto, ConsoleListQuery, ConsoleRequest } from '@/types/api'
import { request } from './http'

export const consoleFields = [
  'name',
  'manufacturerId',
  'releaseYear',
  'unitsSold',
] as const satisfies readonly (keyof ConsoleRequest)[]

export function getConsoles(query: ConsoleListQuery = {}): Promise<ConsoleDto[]> {
  return request<ConsoleDto[]>('/consoles', { query: { ...query } })
}

export function getConsole(id: number): Promise<ConsoleDto> {
  return request<ConsoleDto>(`/consoles/${id}`)
}

export function createConsole(body: ConsoleRequest): Promise<ConsoleDto> {
  return request<ConsoleDto>('/consoles', { method: 'POST', body })
}

export function updateConsole(id: number, body: ConsoleRequest): Promise<void> {
  return request<void>(`/consoles/${id}`, { method: 'PUT', body })
}

export function deleteConsole(id: number): Promise<void> {
  return request<void>(`/consoles/${id}`, { method: 'DELETE' })
}
