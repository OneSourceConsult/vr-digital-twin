using UnityEngine;

public class EnablePassthrough : MonoBehaviour
{
	private bool oneTime = false;
    private void ActivatePassthrough()
    {
        for(int i=0; i<gameObject.transform.childCount; i++)
        {
			DeactivateMeshRenderersAndSons(gameObject.transform.GetChild(i).gameObject, false);
        }
        GameObject.Find("OVRCameraRig").GetComponent<OVRPassthroughLayer>().enabled = true;
	}

    private void DeactivatePassthrough()
    {
		GameObject.Find("OVRCameraRig").GetComponent<OVRPassthroughLayer>().enabled = false;
		for (int i = 0; i < gameObject.transform.childCount; i++)
		{
			DeactivateMeshRenderersAndSons(gameObject.transform.GetChild(i).gameObject, true);
		}
	}

	void DeactivateMeshRenderersAndSons(GameObject objeto, bool state)
	{
		MeshRenderer meshRenderer;
		if (objeto.TryGetComponent<MeshRenderer>(out meshRenderer))
		{
			meshRenderer.enabled = state;
		}
		else
		{
			objeto.SetActive(state);
		}

		foreach (Transform child in objeto.transform)
		{
			DeactivateMeshRenderersAndSons(child.gameObject, state);
		}
	}

    private void Update()
	{
		if (OVRInput.GetDown(OVRInput.Button.Three))
		{
			if (!oneTime)
			{
				ActivatePassthrough();
			}
			else
			{
				DeactivatePassthrough();
			}
			oneTime = !oneTime;
		}
	}
}