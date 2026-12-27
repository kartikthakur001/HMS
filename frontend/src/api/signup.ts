import { signUpErrorMessage, type SignUpRequest } from '../auth/signupForm'
import { ApiError, BASE_URL } from './client'

// Patient self sign-up. Anonymous; the API creates the patient record and a Patient login together and answers with
// a JWT, so the new patient is signed in straight away. Kept out of client.ts so it doesn't overlap other open work there.
export async function signUpPatient(request: SignUpRequest): Promise<string> {
  const response = await fetch(`${BASE_URL}/Auth/SignUpPatientAsync`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  })
  const text = (await response.text()).trim()
  if (!response.ok) throw new ApiError(response.status, signUpErrorMessage(response.status, text))
  return text.startsWith('"') ? (JSON.parse(text) as string) : text
}
