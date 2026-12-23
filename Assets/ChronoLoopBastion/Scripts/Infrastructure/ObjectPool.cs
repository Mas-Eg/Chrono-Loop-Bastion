using System.Collections.Generic;using UnityEngine;
namespace ChronoLoop.Infrastructure {
 public sealed class ObjectPool:MonoBehaviour {
  [SerializeField]GameObject prefab;[SerializeField]int prewarm=16;readonly Queue<GameObject>queue=new Queue<GameObject>();
  void Awake(){for(int i=0;i<prewarm&&prefab;i++)Create();}
  GameObject Create(){var go=Instantiate(prefab,transform);go.SetActive(false);var item=go.GetComponent<PooledItem>()??go.AddComponent<PooledItem>();item.Owner=this;queue.Enqueue(go);return go;}
  public GameObject Get(Vector3 pos,Quaternion rot){if(!prefab)return null;if(queue.Count==0)Create();var go=queue.Dequeue();go.transform.SetPositionAndRotation(pos,rot);go.SetActive(true);return go;}
  internal void Release(GameObject go){go.SetActive(false);go.transform.SetParent(transform);queue.Enqueue(go);}
 }
 public sealed class PooledItem:MonoBehaviour {internal ObjectPool Owner;public void Return(){if(Owner)Owner.Release(gameObject);else Destroy(gameObject);}}
}
